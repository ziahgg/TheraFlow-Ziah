# NestJS → ASP.NET Core: a concept map

Notes written while building TheraFlow, coming from a NestJS background. The frameworks solve
the same problems — modularity, DI, request pipelines, ORM mapping, declarative routing — but
make different tradeoffs about where "magic" lives. The short version: Nest leans on decorators
and reflection to infer wiring automatically; ASP.NET Core makes you write the wiring down
explicitly (usually in `Program.cs`), which is more typing but means the dependency graph is
never a mystery — it's just code you can read top to bottom.

| NestJS | ASP.NET Core | What's actually different |
|---|---|---|
| Modules | Class library projects | See below |
| Providers | DI-registered services | See below |
| Guards | Authorization policies | See below |
| Interceptors | Middleware / filters / EF interceptors | See below |
| TypeORM | EF Core | See below |
| Decorators | Attributes | See below |

---

## Modules → projects

A Nest `@Module` is a *runtime* container: an object graph Nest assembles at startup from
metadata. A TheraFlow module (`TheraFlow.Scheduling`, `TheraFlow.Billing`, ...) is a *compile-time*
boundary: a separate `.csproj` class library. There's no module object, no `imports`/`exports`
array — the project reference graph itself is the enforcement mechanism. If `TheraFlow.Billing`
tried to reference `TheraFlow.Scheduling` directly, that's a build error, not a runtime
misconfiguration you'd only catch in a code review. This is the biggest mental shift: Nest
modules are declared, .NET modules are *structural*.

```typescript
// NestJS
@Module({
  controllers: [SchedulingController],
  providers: [SchedulingService],
  exports: [SchedulingService],
})
export class SchedulingModule {}
```

```xml
<!-- TheraFlow.Scheduling.csproj — the whole "module declaration" -->
<ItemGroup>
  <ProjectReference Include="..\TheraFlow.Shared\TheraFlow.Shared.csproj" />
</ItemGroup>
```

## Providers → DI-registered services

Both are constructor injection with a scoped/singleton/transient lifetime. The difference is
*how* the container learns about a class. Nest infers it from `@Injectable()` plus the module's
`providers` array — mark the class, list it once, done. ASP.NET Core has no class-level
"injectable" marker at all; a plain C# class becomes DI-eligible the moment you register it,
explicitly, in `Program.cs`. Nothing about the class itself says "I'm a service."

```typescript
// NestJS
@Injectable()
export class AppointmentSchedulingService {
  constructor(@InjectRepository(Appointment) private repo: Repository<Appointment>) {}
}
```

```csharp
// ASP.NET Core — TheraFlow.Scheduling/Application/AppointmentSchedulingService.cs
public class AppointmentSchedulingService(ISchedulingDbContext db, ActingTherapistResolver resolver) { /* ... */ }

// Program.cs — the registration Nest would have inferred
builder.Services.AddScoped<AppointmentSchedulingService>();
```

## Guards → authorization policies

A Nest guard is a class implementing `canActivate()`, applied via `@UseGuards(...)` — imperative
logic you write per guard. ASP.NET Core's `[Authorize(Policy = "...")]` is declarative: the
*policy* (what roles/claims satisfy it) is defined once, centrally, and every endpoint just names
which policy it needs. TheraFlow never writes a "does this user have role X" check by hand at the
controller — that logic lives in one place (`AddAuthorizationBuilder().AddPolicy(...)` in
`Program.cs`), and endpoints declare intent, not mechanism.

```typescript
// NestJS
@UseGuards(AuthGuard, RolesGuard)
@Roles('Admin')
@Post('therapists')
create(@Body() dto: CreateTherapistDto) { /* ... */ }
```

```csharp
// ASP.NET Core
[Authorize(Policy = Policies.RequireAdmin)]
[HttpPost]
public async Task<ActionResult<TherapistResponse>> Create(CreateTherapistRequest request) { /* ... */ }

// Program.cs, defined once
.AddPolicy(Policies.RequireAdmin, policy => policy.RequireRole(Roles.Admin))
```

Resource-level checks (a Therapist may only manage *their own* patients) don't fit a static
policy in either framework — both push that down into application code. TheraFlow does it in the
service layer (`SchedulingAuthorization.EnsureCanManage(...)`), the same place a Nest app would
put an equivalent check inside the service method itself.

## Interceptors → middleware, filters, *and* something Nest doesn't really have

This is the one where the vocabulary overlaps but the concepts split apart. A Nest interceptor
wraps a request/response like an RxJS operator (`intercept(context, next)`) and is used for
everything from logging to response transformation. ASP.NET Core splits that single concept into
three, by *where* it operates:

- **Middleware** — wraps the whole HTTP pipeline, framework-agnostic, closest analog to a Nest
  interceptor. TheraFlow's `RequestLoggingMiddleware` and `ExceptionHandlingMiddleware` are this.
- **Action filters** — wrap a specific controller action, closer to a Nest interceptor scoped
  with `@UseInterceptors()` on one route.
- **EF Core `SaveChangesInterceptor`** — this one has no real Nest equivalent. It intercepts at
  the *database* layer, not the HTTP layer: `TheraFlow.Api.Audit.AuditCaptureInterceptor` hooks
  `SavingChangesAsync`/`SavedChangesAsync` on the DbContext itself to capture every Create/Update/
  Delete on patient-related entities automatically, regardless of which controller triggered it.
  TypeORM has subscribers that are conceptually similar, but "interceptor" specifically means
  something ORM-level in EF Core that it doesn't in Nest.

```typescript
// NestJS — HTTP-layer interceptor
@Injectable()
export class LoggingInterceptor implements NestInterceptor {
  intercept(context: ExecutionContext, next: CallHandler) {
    return next.handle().pipe(tap(() => console.log('request handled')));
  }
}
```

```csharp
// ASP.NET Core — middleware (HTTP layer, closest analog)
public class RequestLoggingMiddleware(RequestDelegate next, ILogger<RequestLoggingMiddleware> logger) {
    public async Task InvokeAsync(HttpContext context) {
        await next(context);
        logger.LogInformation("{Method} {Path} responded {Status}", context.Request.Method, context.Request.Path, context.Response.StatusCode);
    }
}
```

## TypeORM → EF Core

Both are full ORMs with change tracking, migrations, and a fluent query API. The mapping-metadata
style is the visible difference: TypeORM decorates the entity class itself (`@Entity`, `@Column`,
`@PrimaryGeneratedColumn`), so the entity and its persistence mapping are one file. TheraFlow
uses EF Core's Fluent API instead of data-annotation attributes — entities stay plain C# with zero
persistence concerns, and a separate `IEntityTypeConfiguration<T>` class per entity owns the
mapping. That separation is a deliberate choice (not required by EF Core) that keeps domain
entities free to encapsulate behavior (private setters, factory methods, invariant-enforcing
methods) without fighting an ORM that wants public settable properties.

```typescript
// TypeORM — mapping lives on the entity
@Entity('appointments')
export class Appointment {
  @PrimaryGeneratedColumn('uuid') id: string;
  @Column({ type: 'enum', enum: AppointmentStatus }) status: AppointmentStatus;
}
```

```csharp
// EF Core — entity stays plain; TheraFlow.Scheduling/Persistence/AppointmentConfiguration.cs owns the mapping
public class Appointment : BaseEntity {
    public AppointmentStatus Status { get; private set; } // no ORM attributes at all
}

public class AppointmentConfiguration : IEntityTypeConfiguration<Appointment> {
    public void Configure(EntityTypeBuilder<Appointment> builder) =>
        builder.ToTable("appointments", "scheduling").Property(a => a.Status).HasConversion<string>();
}
```

## Decorators → attributes

Structurally these are the same idea (metadata attached to a class/method, read at runtime to
change behavior), but they come from opposite directions. TypeScript decorators are a
comparatively recent stage-3 proposal that Nest leans on heavily via `reflect-metadata` to
simulate a type system Nest itself needs at runtime (TypeScript's types vanish at compile time).
C# attributes have existed since .NET 1.0 and are a first-class CLR construct — no companion
library, no runtime reflection shimming required, and the compiler itself understands them well
enough to enforce usage (e.g. `[Required]` integrates with model binding validation natively).

```typescript
// NestJS
@Controller('scheduling/appointments')
export class AppointmentsController {
  @Post()
  schedule(@Body() dto: ScheduleAppointmentDto) { /* ... */ }
}
```

```csharp
// ASP.NET Core
[ApiController]
[Route("api/scheduling/appointments")]
public class AppointmentsController : ControllerBase {
    [HttpPost]
    public async Task<ActionResult<AppointmentResponse>> Schedule(ScheduleAppointmentRequest request) { /* ... */ }
}
```

---

## The thing that took longest to stop fighting

Nest's DI container will happily wire up anything it can find via module metadata, which feels
fast right up until a circular-import or "provider not found in this module's scope" error sends
you spelunking through `imports`/`exports` arrays across five files. ASP.NET Core's "everything is
registered by hand in `Program.cs`" felt like a step backward at first — until the project grew to
seven modules and `Program.cs` was still the single, complete, linearly-readable answer to "what
depends on what." The verbosity is the feature.
