using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.Extensions.DependencyInjection;
using TheraFlow.Api.Contracts;
using TheraFlow.Api.Data;
using TheraFlow.ClinicalNotes.Projections;

namespace TheraFlow.IntegrationTests.Audit;

public class AuditApiTests(TheraFlowApiFactory factory) : IClassFixture<TheraFlowApiFactory>
{
    private const string DevPassword = "P@ssword123!";

    [Fact]
    public async Task PatientCreateAndRead_ProducesExpectedAuditEntries()
    {
        var client = factory.CreateClient();
        var admin = await RegisterAsync(client, "audit-admin@theraflow.dev", "Audit Admin", "Admin");
        var therapist = await RegisterAsync(client, "audit-therapist@theraflow.dev", "Dr. Audit", "Therapist");

        var therapistResponse = await PostAuthorizedAsync(client, admin.Token, "/api/scheduling/therapists",
            new CreateTherapistRequest("Dr. Audit", "LIC-AUDIT-01", therapist.UserId));
        var schedulingTherapist = await therapistResponse.Content.ReadFromJsonAsync<TherapistResponse>();

        var patientResponse = await PostAuthorizedAsync(client, therapist.Token, "/api/scheduling/patients",
            new CreatePatientRequest("Audit Patient", new DateOnly(1990, 1, 1), $"{Guid.NewGuid():N}@example.com", null, schedulingTherapist!.Id));
        Assert.Equal(HttpStatusCode.Created, patientResponse.StatusCode);
        var patient = await patientResponse.Content.ReadFromJsonAsync<PatientResponse>();

        var getResponse = await client.SendAsync(
            AuthorizedRequest(HttpMethod.Get, $"/api/scheduling/patients/{patient!.Id}", therapist.Token));
        Assert.Equal(HttpStatusCode.OK, getResponse.StatusCode);

        var entries = await QueryAuditAsync(client, admin.Token, $"patientId={patient.Id}");

        // "Create" is captured automatically by the EF Core interceptor (Patient implements
        // IPatientRelatedEntity); "Read" is the explicit call in PatientDirectoryService.GetAsync.
        Assert.Contains(entries, e => e.Action == "Create" && e.EntityType == "Patient" && e.EntityId == patient.Id);
        Assert.Contains(entries, e => e.Action == "Read" && e.EntityType == "Patient" && e.EntityId == patient.Id);
    }

    [Fact]
    public async Task ClinicalNoteSignAndRead_ProducesExplicitAuditEntries()
    {
        var client = factory.CreateClient();
        var admin = await RegisterAsync(client, "audit-note-admin@theraflow.dev", "Note Admin", "Admin");
        var therapist = await RegisterAsync(client, "audit-note-therapist@theraflow.dev", "Dr. Note Audit", "Therapist");

        var (appointmentId, patientId) = await SeedTherapistAndAppointmentAsync(therapist.UserId);

        var createResponse = await PostAuthorizedAsync(client, therapist.Token, "/api/clinical-notes",
            new CreateClinicalNoteRequest(appointmentId, "Audit test content."));
        var note = await createResponse.Content.ReadFromJsonAsync<ClinicalNoteResponse>();

        await PostAuthorizedAsync(client, therapist.Token, $"/api/clinical-notes/{note!.Id}/sign", null);
        await client.SendAsync(AuthorizedRequest(HttpMethod.Get, $"/api/clinical-notes/{note.Id}", therapist.Token));

        var entries = await QueryAuditAsync(client, admin.Token, $"patientId={patientId}");

        Assert.Contains(entries, e => e.Action == "Create" && e.EntityType == "ClinicalNote" && e.EntityId == note.Id);
        Assert.Contains(entries, e => e.Action == "Sign" && e.EntityType == "ClinicalNote" && e.EntityId == note.Id);
        Assert.Contains(entries, e => e.Action == "Read" && e.EntityType == "ClinicalNote" && e.EntityId == note.Id);
    }

    [Fact]
    public async Task AuditEndpoint_RequiresAdmin_TherapistAndBillingStaffAreForbidden()
    {
        var client = factory.CreateClient();
        var therapistToken = await LoginAsync(client, "therapist@theraflow.dev");
        var billingToken = await LoginAsync(client, "billing@theraflow.dev");

        var therapistResponse = await client.SendAsync(AuthorizedRequest(HttpMethod.Get, "/api/audit", therapistToken));
        var billingResponse = await client.SendAsync(AuthorizedRequest(HttpMethod.Get, "/api/audit", billingToken));

        Assert.Equal(HttpStatusCode.Forbidden, therapistResponse.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, billingResponse.StatusCode);
    }

    [Fact]
    public async Task ActionFilter_OnlyReturnsEntriesMatchingTheRequestedAction()
    {
        var client = factory.CreateClient();
        var admin = await RegisterAsync(client, "audit-filter-admin@theraflow.dev", "Filter Admin", "Admin");
        var therapist = await RegisterAsync(client, "audit-filter-therapist@theraflow.dev", "Dr. Filter", "Therapist");

        var therapistResponse = await PostAuthorizedAsync(client, admin.Token, "/api/scheduling/therapists",
            new CreateTherapistRequest("Dr. Filter", "LIC-AUDIT-02", therapist.UserId));
        var schedulingTherapist = await therapistResponse.Content.ReadFromJsonAsync<TherapistResponse>();

        var patientResponse = await PostAuthorizedAsync(client, therapist.Token, "/api/scheduling/patients",
            new CreatePatientRequest("Filter Patient", new DateOnly(1990, 1, 1), $"{Guid.NewGuid():N}@example.com", null, schedulingTherapist!.Id));
        var patient = await patientResponse.Content.ReadFromJsonAsync<PatientResponse>();

        var deleteResponse = await client.SendAsync(
            AuthorizedRequest(HttpMethod.Delete, $"/api/scheduling/patients/{patient!.Id}", admin.Token));
        Assert.Equal(HttpStatusCode.NoContent, deleteResponse.StatusCode);

        var createEntries = await QueryAuditAsync(client, admin.Token, $"patientId={patient.Id}&action=Create");
        Assert.NotEmpty(createEntries);
        Assert.All(createEntries, e => Assert.Equal("Create", e.Action));

        var deleteEntries = await QueryAuditAsync(client, admin.Token, $"patientId={patient.Id}&action=Delete");
        Assert.NotEmpty(deleteEntries);
        Assert.All(deleteEntries, e => Assert.Equal("Delete", e.Action));
        Assert.DoesNotContain(deleteEntries, e => e.Action == "Create");
    }

    // --- helpers ---

    private static async Task<List<AuditEntryResponse>> QueryAuditAsync(HttpClient client, string adminToken, string queryString)
    {
        var response = await client.SendAsync(AuthorizedRequest(HttpMethod.Get, $"/api/audit?{queryString}", adminToken));
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<List<AuditEntryResponse>>())!;
    }

    /// <summary>Seeds a TherapistDirectoryEntry + AppointmentDirectoryEntry directly, same
    /// deliberate speed tradeoff as TheraFlow.IntegrationTests.ClinicalNotes.ClinicalNotesApiTests
    /// — this test is about audit capture, not the cross-module projection pipeline.</summary>
    private async Task<(Guid AppointmentId, Guid PatientId)> SeedTherapistAndAppointmentAsync(Guid identityUserId)
    {
        var therapistId = Guid.NewGuid();
        var appointmentId = Guid.NewGuid();
        var patientId = Guid.NewGuid();

        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        db.TherapistDirectoryEntries.Add(new TherapistDirectoryEntry { TherapistId = therapistId, IdentityUserId = identityUserId });
        db.AppointmentDirectoryEntries.Add(new AppointmentDirectoryEntry
        {
            AppointmentId = appointmentId,
            TherapistId = therapistId,
            PatientId = patientId,
        });

        await db.SaveChangesAsync();
        return (appointmentId, patientId);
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

    private static Task<HttpResponseMessage> PostAuthorizedAsync(HttpClient client, string token, string url, object? body)
    {
        var request = AuthorizedRequest(HttpMethod.Post, url, token);
        request.Content = body is null ? null : JsonContent.Create(body);
        return client.SendAsync(request);
    }

    private static HttpRequestMessage AuthorizedRequest(HttpMethod method, string url, string token)
    {
        var request = new HttpRequestMessage(method, url);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return request;
    }
}
