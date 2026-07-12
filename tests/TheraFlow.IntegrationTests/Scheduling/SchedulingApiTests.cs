using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using TheraFlow.Api.Contracts;
using TheraFlow.Api.Data;

namespace TheraFlow.IntegrationTests.Scheduling;

public class SchedulingApiTests(TheraFlowApiFactory factory) : IClassFixture<TheraFlowApiFactory>
{
    private const string DevPassword = "P@ssword123!";

    [Fact]
    public async Task HappyPath_ScheduleThenComplete_Succeeds()
    {
        var client = factory.CreateClient();
        var admin = await LoginAsync(client, "admin@theraflow.dev");
        var therapistUser = await LoginAsync(client, "therapist@theraflow.dev");

        var therapistId = await CreateTherapistAsync(client, admin.Token, therapistUser.UserId, "Dr. Happy Path");
        await AddAvailabilityAsync(client, therapistUser.Token, therapistId, DayOfWeek.Monday, new TimeOnly(9, 0), new TimeOnly(17, 0));
        var patientId = await CreatePatientAsync(client, therapistUser.Token, therapistId, "Happy Path Patient");

        var start = NextDateFor(DayOfWeek.Monday).ToDateTime(new TimeOnly(10, 0), DateTimeKind.Utc);
        var end = start.AddHours(1);

        var scheduleResponse = await PostAuthorizedAsync(client, therapistUser.Token, "/api/scheduling/appointments",
            new ScheduleAppointmentRequest(therapistId, patientId, start, end));
        Assert.Equal(HttpStatusCode.Created, scheduleResponse.StatusCode);
        var appointment = await scheduleResponse.Content.ReadFromJsonAsync<AppointmentResponse>();
        Assert.NotNull(appointment);
        Assert.Equal("Scheduled", appointment!.Status);

        var completeResponse = await PostAuthorizedAsync(
            client, therapistUser.Token, $"/api/scheduling/appointments/{appointment.Id}/complete", null);
        Assert.Equal(HttpStatusCode.OK, completeResponse.StatusCode);
        var completed = await completeResponse.Content.ReadFromJsonAsync<AppointmentResponse>();
        Assert.Equal("Completed", completed!.Status);
    }

    [Fact]
    public async Task Schedule_OverlappingAppointment_ReturnsConflict()
    {
        var client = factory.CreateClient();
        var admin = await LoginAsync(client, "admin@theraflow.dev");
        var therapistUser = await RegisterAsync(client, "conflict-therapist@theraflow.dev", "Conflict Therapist", "Therapist");

        var therapistId = await CreateTherapistAsync(client, admin.Token, therapistUser.UserId, "Dr. Conflict");
        await AddAvailabilityAsync(client, therapistUser.Token, therapistId, DayOfWeek.Tuesday, new TimeOnly(9, 0), new TimeOnly(17, 0));
        var patientId = await CreatePatientAsync(client, therapistUser.Token, therapistId, "Conflict Patient");

        var start = NextDateFor(DayOfWeek.Tuesday).ToDateTime(new TimeOnly(10, 0), DateTimeKind.Utc);
        var end = start.AddHours(1);

        var firstResponse = await PostAuthorizedAsync(client, therapistUser.Token, "/api/scheduling/appointments",
            new ScheduleAppointmentRequest(therapistId, patientId, start, end));
        Assert.Equal(HttpStatusCode.Created, firstResponse.StatusCode);

        // Overlaps the first appointment by 30 minutes.
        var secondResponse = await PostAuthorizedAsync(client, therapistUser.Token, "/api/scheduling/appointments",
            new ScheduleAppointmentRequest(therapistId, patientId, start.AddMinutes(30), end.AddMinutes(30)));

        Assert.Equal(HttpStatusCode.Conflict, secondResponse.StatusCode);
    }

    [Fact]
    public async Task CompletingAppointment_WritesAppointmentCompletedEventToOutbox()
    {
        var client = factory.CreateClient();
        var admin = await LoginAsync(client, "admin@theraflow.dev");
        var therapistUser = await RegisterAsync(client, "outbox-therapist@theraflow.dev", "Outbox Therapist", "Therapist");

        var therapistId = await CreateTherapistAsync(client, admin.Token, therapistUser.UserId, "Dr. Outbox");
        await AddAvailabilityAsync(client, therapistUser.Token, therapistId, DayOfWeek.Wednesday, new TimeOnly(9, 0), new TimeOnly(17, 0));
        var patientId = await CreatePatientAsync(client, therapistUser.Token, therapistId, "Outbox Patient");

        var start = NextDateFor(DayOfWeek.Wednesday).ToDateTime(new TimeOnly(10, 0), DateTimeKind.Utc);
        var end = start.AddHours(1);

        var scheduleResponse = await PostAuthorizedAsync(client, therapistUser.Token, "/api/scheduling/appointments",
            new ScheduleAppointmentRequest(therapistId, patientId, start, end));
        var appointment = await scheduleResponse.Content.ReadFromJsonAsync<AppointmentResponse>();

        var completeResponse = await PostAuthorizedAsync(
            client, therapistUser.Token, $"/api/scheduling/appointments/{appointment!.Id}/complete", null);
        Assert.Equal(HttpStatusCode.OK, completeResponse.StatusCode);

        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var outboxMessage = await db.OutboxMessages
            .Where(m => m.Type == "TheraFlow.Shared.Events.Scheduling.AppointmentCompleted")
            .Where(m => m.Payload.Contains(appointment.Id.ToString()))
            .SingleOrDefaultAsync();

        Assert.NotNull(outboxMessage);
    }

    // --- helpers ---

    private static async Task<(string Token, Guid UserId)> LoginAsync(HttpClient client, string email)
    {
        var response = await client.PostAsJsonAsync("/api/auth/login", new LoginRequest(email, DevPassword));
        response.EnsureSuccessStatusCode();
        var auth = await response.Content.ReadFromJsonAsync<AuthResponse>();
        return (auth!.Token, auth.UserId);
    }

    private static async Task<(string Token, Guid UserId)> RegisterAsync(HttpClient client, string email, string displayName, string role)
    {
        var response = await client.PostAsJsonAsync("/api/auth/register", new RegisterRequest(email, DevPassword, displayName, role));
        response.EnsureSuccessStatusCode();
        var auth = await response.Content.ReadFromJsonAsync<AuthResponse>();
        return (auth!.Token, auth.UserId);
    }

    private static async Task<Guid> CreateTherapistAsync(HttpClient client, string adminToken, Guid identityUserId, string fullName)
    {
        var response = await PostAuthorizedAsync(client, adminToken, "/api/scheduling/therapists",
            new CreateTherapistRequest(fullName, $"LIC-{Guid.NewGuid():N}"[..12], identityUserId));
        response.EnsureSuccessStatusCode();
        var therapist = await response.Content.ReadFromJsonAsync<TherapistResponse>();
        return therapist!.Id;
    }

    private static async Task AddAvailabilityAsync(
        HttpClient client, string therapistToken, Guid therapistId, DayOfWeek day, TimeOnly start, TimeOnly end)
    {
        var response = await PostAuthorizedAsync(client, therapistToken, $"/api/scheduling/therapists/{therapistId}/availability",
            new CreateAvailabilityRequest(day, start, end));
        response.EnsureSuccessStatusCode();
    }

    private static async Task<Guid> CreatePatientAsync(HttpClient client, string therapistToken, Guid therapistId, string fullName)
    {
        var response = await PostAuthorizedAsync(client, therapistToken, "/api/scheduling/patients",
            new CreatePatientRequest(fullName, new DateOnly(1990, 1, 1), $"{Guid.NewGuid():N}@example.com", null, therapistId));
        response.EnsureSuccessStatusCode();
        var patient = await response.Content.ReadFromJsonAsync<PatientResponse>();
        return patient!.Id;
    }

    private static async Task<HttpResponseMessage> PostAuthorizedAsync(HttpClient client, string token, string url, object? body)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, url)
        {
            Content = body is null ? null : JsonContent.Create(body),
        };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return await client.SendAsync(request);
    }

    /// <summary>The next occurrence of <paramref name="dayOfWeek"/> at least a full week out, so
    /// tests never collide with "today" regardless of when the suite runs.</summary>
    private static DateOnly NextDateFor(DayOfWeek dayOfWeek)
    {
        var date = DateOnly.FromDateTime(DateTime.UtcNow).AddDays(7);
        while (date.DayOfWeek != dayOfWeek)
        {
            date = date.AddDays(1);
        }

        return date;
    }
}
