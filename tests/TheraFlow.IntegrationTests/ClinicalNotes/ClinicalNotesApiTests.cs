using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using TheraFlow.Api.Contracts;
using TheraFlow.Api.Data;
using TheraFlow.ClinicalNotes.Projections;

namespace TheraFlow.IntegrationTests.ClinicalNotes;

public class ClinicalNotesApiTests(TheraFlowApiFactory factory) : IClassFixture<TheraFlowApiFactory>
{
    private const string DevPassword = "P@ssword123!";

    [Fact]
    public async Task SignThenAttemptEdit_EditFailsWithConflict()
    {
        var client = factory.CreateClient();
        var therapist = await RegisterAsync(client, "sign-edit-therapist@theraflow.dev", "Dr. Sign Edit", "Therapist");
        var (_, appointmentId) = await SeedTherapistAndAppointmentAsync(therapist.UserId);

        var note = await CreateDraftAsync(client, therapist.Token, appointmentId, "Initial session note.");

        var signResponse = await PostAuthorizedAsync(client, therapist.Token, $"/api/clinical-notes/{note.Id}/sign", null);
        Assert.Equal(HttpStatusCode.OK, signResponse.StatusCode);

        var editResponse = await SendAuthorizedAsync(client, HttpMethod.Put, therapist.Token, $"/api/clinical-notes/{note.Id}",
            new UpdateClinicalNoteRequest("Trying to sneak an edit in after signing."));

        Assert.Equal(HttpStatusCode.Conflict, editResponse.StatusCode);

        // The stored content must be untouched by the failed edit attempt.
        var getResponse = await client.SendAsync(AuthorizedRequest(HttpMethod.Get, $"/api/clinical-notes/{note.Id}", therapist.Token));
        var reloaded = await getResponse.Content.ReadFromJsonAsync<ClinicalNoteResponse>();
        Assert.Equal("Initial session note.", reloaded!.Content);
    }

    [Fact]
    public async Task AmendmentFlow_AppendsWithoutAlteringOriginalContent()
    {
        var client = factory.CreateClient();
        var therapist = await RegisterAsync(client, "amend-therapist@theraflow.dev", "Dr. Amend", "Therapist");
        var (_, appointmentId) = await SeedTherapistAndAppointmentAsync(therapist.UserId);

        var note = await CreateDraftAsync(client, therapist.Token, appointmentId, "Original clinical content.");
        await PostAuthorizedAsync(client, therapist.Token, $"/api/clinical-notes/{note.Id}/sign", null);

        var amendResponse = await PostAuthorizedAsync(client, therapist.Token, $"/api/clinical-notes/{note.Id}/amendments",
            new AddAmendmentRequest("Addendum with clarifying detail.", "Patient called back with more detail."));
        Assert.Equal(HttpStatusCode.Created, amendResponse.StatusCode);

        var getResponse = await client.SendAsync(AuthorizedRequest(HttpMethod.Get, $"/api/clinical-notes/{note.Id}", therapist.Token));
        var reloaded = await getResponse.Content.ReadFromJsonAsync<ClinicalNoteResponse>();

        Assert.Equal("Original clinical content.", reloaded!.Content); // append-only: original untouched
        Assert.Single(reloaded.Amendments);
        Assert.Equal("Addendum with clarifying detail.", reloaded.Amendments[0].Content);
    }

    [Fact]
    public async Task BillingStaff_CannotReadContent_ButCanSeeMetadataWithNoContentField()
    {
        var client = factory.CreateClient();
        var therapist = await RegisterAsync(client, "billing-denial-therapist@theraflow.dev", "Dr. Billing Denial", "Therapist");
        var (_, appointmentId) = await SeedTherapistAndAppointmentAsync(therapist.UserId);

        var note = await CreateDraftAsync(client, therapist.Token, appointmentId, "Sensitive clinical content.");
        await PostAuthorizedAsync(client, therapist.Token, $"/api/clinical-notes/{note.Id}/sign", null);

        var billingToken = await LoginAsync(client, "billing@theraflow.dev");

        var contentResponse = await client.SendAsync(AuthorizedRequest(HttpMethod.Get, $"/api/clinical-notes/{note.Id}", billingToken));
        Assert.Equal(HttpStatusCode.Forbidden, contentResponse.StatusCode);

        var metadataResponse = await client.SendAsync(
            AuthorizedRequest(HttpMethod.Get, $"/api/clinical-notes/by-appointment/{appointmentId}", billingToken));
        Assert.Equal(HttpStatusCode.OK, metadataResponse.StatusCode);

        var rawJson = await metadataResponse.Content.ReadAsStringAsync();
        Assert.DoesNotContain("content", rawJson, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("Sensitive clinical content", rawJson, StringComparison.OrdinalIgnoreCase);

        var metadata = await metadataResponse.Content.ReadFromJsonAsync<ClinicalNoteMetadataResponse>();
        Assert.True(metadata!.Exists);
        Assert.Equal("Signed", metadata.Status);
    }

    /// <summary>
    /// Unlike the tests above (which seed the read model directly for speed), this test drives the
    /// real Scheduling API and waits for the outbox dispatcher's real 5s poll to project
    /// TherapistProfileCreated and AppointmentScheduled into ClinicalNotes' local read models —
    /// proving the cross-module event wiring itself, not just ClinicalNotes' own business rules.
    /// </summary>
    [Fact]
    public async Task SchedulingEvents_ProjectIntoClinicalNotesReadModels_ThenNoteCanBeCreated()
    {
        var client = factory.CreateClient();
        var admin = await RegisterAsync(client, "e2e-admin@theraflow.dev", "E2E Admin", "Admin");
        var therapist = await RegisterAsync(client, "e2e-therapist@theraflow.dev", "Dr. E2E", "Therapist");

        var therapistResponse = await PostAuthorizedAsync(client, admin.Token, "/api/scheduling/therapists",
            new CreateTherapistRequest("Dr. E2E", "LIC-E2E-01", therapist.UserId));
        var schedulingTherapist = await therapistResponse.Content.ReadFromJsonAsync<TherapistResponse>();

        await PostAuthorizedAsync(client, therapist.Token, $"/api/scheduling/therapists/{schedulingTherapist!.Id}/availability",
            new CreateAvailabilityRequest(DayOfWeek.Thursday, new TimeOnly(9, 0), new TimeOnly(17, 0)));

        var patientResponse = await PostAuthorizedAsync(client, therapist.Token, "/api/scheduling/patients",
            new CreatePatientRequest("E2E Patient", new DateOnly(1992, 6, 1), $"{Guid.NewGuid():N}@example.com", null, schedulingTherapist.Id));
        var patient = await patientResponse.Content.ReadFromJsonAsync<PatientResponse>();

        var start = NextDateFor(DayOfWeek.Thursday).ToDateTime(new TimeOnly(10, 0), DateTimeKind.Utc);
        var appointmentResponse = await PostAuthorizedAsync(client, therapist.Token, "/api/scheduling/appointments",
            new ScheduleAppointmentRequest(schedulingTherapist.Id, patient!.Id, start, start.AddHours(1)));
        var appointment = await appointmentResponse.Content.ReadFromJsonAsync<AppointmentResponse>();

        // Poll for the projection instead of a single fixed sleep — the dispatcher ticks every 5s,
        // so give it a couple of ticks' worth of headroom.
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var deadline = DateTime.UtcNow.AddSeconds(15);
        AppointmentDirectoryEntry? projectedAppointment = null;
        while (DateTime.UtcNow < deadline)
        {
            projectedAppointment = await db.AppointmentDirectoryEntries
                .AsNoTracking()
                .FirstOrDefaultAsync(a => a.AppointmentId == appointment!.Id);
            if (projectedAppointment is not null)
            {
                break;
            }

            await Task.Delay(500);
        }

        Assert.NotNull(projectedAppointment);
        Assert.Equal(schedulingTherapist.Id, projectedAppointment!.TherapistId);

        var note = await CreateDraftAsync(client, therapist.Token, appointment!.Id, "Real end-to-end note content.");
        Assert.Equal("Draft", note.Status);
    }

    // --- helpers ---

    private static async Task<ClinicalNoteResponse> CreateDraftAsync(HttpClient client, string token, Guid appointmentId, string content)
    {
        var response = await PostAuthorizedAsync(client, token, "/api/clinical-notes",
            new CreateClinicalNoteRequest(appointmentId, content));
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<ClinicalNoteResponse>())!;
    }

    /// <summary>
    /// Seeds a TherapistDirectoryEntry + AppointmentDirectoryEntry directly, bypassing the real
    /// Scheduling API and outbox dispatch. Deliberate speed/determinism tradeoff for tests whose
    /// point is ClinicalNotes' own business rules, not the cross-module projection pipeline (that
    /// pipeline gets its own dedicated end-to-end test above).
    /// </summary>
    private async Task<(Guid TherapistId, Guid AppointmentId)> SeedTherapistAndAppointmentAsync(Guid identityUserId)
    {
        var therapistId = Guid.NewGuid();
        var appointmentId = Guid.NewGuid();

        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        db.TherapistDirectoryEntries.Add(new TherapistDirectoryEntry { TherapistId = therapistId, IdentityUserId = identityUserId });
        db.AppointmentDirectoryEntries.Add(new AppointmentDirectoryEntry
        {
            AppointmentId = appointmentId,
            TherapistId = therapistId,
            PatientId = Guid.NewGuid(),
        });

        await db.SaveChangesAsync();
        return (therapistId, appointmentId);
    }

    private static async Task<string> LoginAsync(HttpClient client, string email)
    {
        var response = await client.PostAsJsonAsync("/api/auth/login", new LoginRequest(email, DevPassword));
        response.EnsureSuccessStatusCode();
        var auth = await response.Content.ReadFromJsonAsync<AuthResponse>();
        return auth!.Token;
    }

    private static async Task<(string Token, Guid UserId)> RegisterAsync(HttpClient client, string email, string displayName, string role)
    {
        var response = await client.PostAsJsonAsync("/api/auth/register", new RegisterRequest(email, DevPassword, displayName, role));
        response.EnsureSuccessStatusCode();
        var auth = await response.Content.ReadFromJsonAsync<AuthResponse>();
        return (auth!.Token, auth.UserId);
    }

    private static Task<HttpResponseMessage> PostAuthorizedAsync(HttpClient client, string token, string url, object? body) =>
        SendAuthorizedAsync(client, HttpMethod.Post, token, url, body);

    private static async Task<HttpResponseMessage> SendAuthorizedAsync(
        HttpClient client, HttpMethod method, string token, string url, object? body)
    {
        var request = AuthorizedRequest(method, url, token);
        request.Content = body is null ? null : JsonContent.Create(body);
        return await client.SendAsync(request);
    }

    private static HttpRequestMessage AuthorizedRequest(HttpMethod method, string url, string token)
    {
        var request = new HttpRequestMessage(method, url);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return request;
    }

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
