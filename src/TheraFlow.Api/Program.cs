using System.Reflection;
using System.Text;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authorization.Policy;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using TheraFlow.Api.Audit;
using TheraFlow.Api.Authorization;
using TheraFlow.Api.BackgroundServices;
using TheraFlow.Api.Data;
using TheraFlow.Api.Identity;
using TheraFlow.Api.Middleware;
using TheraFlow.Billing.Application;
using TheraFlow.Scheduling.Application;
using TheraFlow.Shared.Audit;
using TheraFlow.Shared.Outbox;
using TheraFlow.Shared.Security;
using AuditModule = TheraFlow.Audit.Application;
using ClinicalNotesModule = TheraFlow.ClinicalNotes.Application;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

builder.Services.AddControllers()
    .AddJsonOptions(options => options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));
// Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<AuditCaptureInterceptor>();

builder.Services.AddDbContext<AppDbContext>((sp, options) =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("Default"))
        .AddInterceptors(sp.GetRequiredService<AuditCaptureInterceptor>()));

// Module assemblies that contribute MediatR handlers (event publishers and/or subscribers). Add
// to this list as each new module is built.
var moduleAssemblies = new[]
{
    typeof(TheraFlow.Scheduling.Application.AppointmentSchedulingService).Assembly,
    typeof(ClinicalNotesModule.ActingTherapistResolver).Assembly,
    typeof(BillingService).Assembly,
    typeof(TheraFlow.Notifications.Handlers.AppointmentScheduledHandler).Assembly,
};

builder.Services.AddMediatR(cfg => cfg.RegisterServicesFromAssemblies(
    [Assembly.GetExecutingAssembly(), .. moduleAssemblies]));

// All domain event *contracts* live in TheraFlow.Shared (see TheraFlow.Shared.Events.Scheduling
// for why) — modules can subscribe to any event without referencing the module that publishes it.
// One assembly to scan for the outbox dispatcher's type catalog, regardless of how many modules
// contribute events.
builder.Services.AddSingleton(new DomainEventTypeCatalog([typeof(TheraFlow.Shared.Events.IDomainEvent).Assembly]));

builder.Services.AddScoped<ISchedulingDbContext>(sp => sp.GetRequiredService<AppDbContext>());
builder.Services.AddScoped<ActingTherapistResolver>();
builder.Services.AddScoped<TherapistDirectoryService>();
builder.Services.AddScoped<PatientDirectoryService>();
builder.Services.AddScoped<AppointmentSchedulingService>();

builder.Services.AddScoped<ClinicalNotesModule.IClinicalNotesDbContext>(sp => sp.GetRequiredService<AppDbContext>());
builder.Services.AddScoped<ClinicalNotesModule.ActingTherapistResolver>();
builder.Services.AddScoped<ClinicalNotesModule.ClinicalNoteService>();

builder.Services.AddScoped<IBillingDbContext>(sp => sp.GetRequiredService<AppDbContext>());
builder.Services.AddScoped<BillingService>();
builder.Services.Configure<BillingOptions>(builder.Configuration.GetSection(BillingOptions.SectionName));

builder.Services.AddScoped<AuditModule.IAuditDbContext>(sp => sp.GetRequiredService<AppDbContext>());
builder.Services.AddScoped<IAuditLogger, AuditModule.AuditLogger>();
builder.Services.AddScoped<AuditModule.AuditQueryService>();

builder.Services.AddHostedService<OutboxDispatcherService>();

builder.Services
    .AddIdentity<ApplicationUser, IdentityRole<Guid>>(options =>
    {
        options.Password.RequiredLength = 8;
        options.User.RequireUniqueEmail = true;
    })
    .AddEntityFrameworkStores<AppDbContext>()
    .AddDefaultTokenProviders();

builder.Services.Configure<JwtOptions>(builder.Configuration.GetSection(JwtOptions.SectionName));
builder.Services.AddSingleton<IJwtTokenService, JwtTokenService>();

var jwtOptions = builder.Configuration.GetSection(JwtOptions.SectionName).Get<JwtOptions>()
    ?? throw new InvalidOperationException($"Missing '{JwtOptions.SectionName}' configuration section.");

builder.Services
    .AddAuthentication(options =>
    {
        options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
        options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
    })
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = jwtOptions.Issuer,
            ValidateAudience = true,
            ValidAudience = jwtOptions.Audience,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtOptions.Secret)),
            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromSeconds(30),
        };

        // Default behavior for a failed/missing bearer token is a bare 401 with no body —
        // inconsistent with every other error path in this API, which returns problem+json.
        options.Events = new JwtBearerEvents
        {
            OnChallenge = async context =>
            {
                context.HandleResponse();
                context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                context.Response.ContentType = "application/problem+json";

                var problem = new ProblemDetails
                {
                    Status = StatusCodes.Status401Unauthorized,
                    Title = "Unauthorized",
                    Detail = "A valid bearer token is required.",
                    Instance = context.Request.Path,
                };

                await context.Response.WriteAsJsonAsync(problem);
            },
        };
    });

builder.Services.AddSingleton<IAuthorizationMiddlewareResultHandler, ProblemDetailsAuthorizationMiddlewareResultHandler>();

builder.Services.AddAuthorizationBuilder()
    .AddPolicy(Policies.RequireTherapist, policy => policy.RequireRole(Roles.Therapist))
    .AddPolicy(Policies.RequireAdmin, policy => policy.RequireRole(Roles.Admin))
    .AddPolicy(Policies.RequireBillingStaff, policy => policy.RequireRole(Roles.BillingStaff))
    .AddPolicy(Policies.RequireTherapistOrAdmin, policy => policy.RequireRole(Roles.Therapist, Roles.Admin))
    .AddPolicy(Policies.RequireBillingStaffOrAdmin, policy => policy.RequireRole(Roles.BillingStaff, Roles.Admin));

builder.Services.AddHealthChecks()
    .AddNpgSql(
        builder.Configuration.GetConnectionString("Default")!,
        name: "postgres",
        tags: ["ready"]);

// Angular dev server (ng serve) runs on a different origin than the Api. Scoped to Development —
// a real deployment would serve the built Angular app from the same origin (or a configured
// production origin), not from ng serve's dev host.
const string AngularDevClientCorsPolicy = "AngularDevClient";
builder.Services.AddCors(options =>
{
    options.AddPolicy(AngularDevClientCorsPolicy, policy => policy
        // 4200 is `ng serve`'s documented default (see client/README.md quickstart); 4300 is
        // accepted too as a fallback for whenever 4200 is already taken locally.
        .WithOrigins("http://localhost:4200", "http://localhost:4300")
        .AllowAnyHeader()
        .AllowAnyMethod());
});

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();

    using var scope = app.Services.CreateScope();
    await IdentitySeeder.SeedAsync(scope.ServiceProvider);
}

app.UseHttpsRedirection();

if (app.Environment.IsDevelopment())
{
    app.UseCors(AngularDevClientCorsPolicy);
}

app.UseMiddleware<RequestLoggingMiddleware>();
app.UseMiddleware<ExceptionHandlingMiddleware>();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();
app.MapHealthChecks("/health");

app.Run();

// Exposed for WebApplicationFactory<Program> in integration tests.
public partial class Program;
