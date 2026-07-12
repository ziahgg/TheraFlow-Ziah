using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using TheraFlow.Api.Contracts;

namespace TheraFlow.IntegrationTests.Billing;

/// <summary>
/// Proves the event chain end to end: complete an appointment through the real Scheduling API,
/// let the real outbox dispatcher (5s poll) relay AppointmentCompleted, and assert both fan-out
/// consequences actually happened — a Draft invoice exists (Billing) and a follow-up reminder was
/// logged (Notifications) — without either module ever being called directly by the test or by
/// Scheduling.
/// </summary>
public class BillingChainTests(TheraFlowApiFactory factory) : IClassFixture<TheraFlowApiFactory>
{
    private const string DevPassword = "P@ssword123!";

    [Fact]
    public async Task CompletingAppointment_CreatesDraftInvoice_AndProducesFollowUpNotification()
    {
        var client = factory.CreateClient();
        var admin = await RegisterAsync(client, "chain-admin@theraflow.dev", "Chain Admin", "Admin");
        var therapist = await RegisterAsync(client, "chain-therapist@theraflow.dev", "Dr. Chain", "Therapist");

        var therapistResponse = await PostAuthorizedAsync(client, admin.Token, "/api/scheduling/therapists",
            new CreateTherapistRequest("Dr. Chain", "LIC-CHAIN-01", therapist.UserId));
        var schedulingTherapist = await therapistResponse.Content.ReadFromJsonAsync<TherapistResponse>();

        await PostAuthorizedAsync(client, therapist.Token, $"/api/scheduling/therapists/{schedulingTherapist!.Id}/availability",
            new CreateAvailabilityRequest(DayOfWeek.Saturday, new TimeOnly(9, 0), new TimeOnly(17, 0)));

        var patientResponse = await PostAuthorizedAsync(client, therapist.Token, "/api/scheduling/patients",
            new CreatePatientRequest("Chain Patient", new DateOnly(1988, 2, 20), $"{Guid.NewGuid():N}@example.com", null, schedulingTherapist.Id));
        var patient = await patientResponse.Content.ReadFromJsonAsync<PatientResponse>();

        var start = NextDateFor(DayOfWeek.Saturday).ToDateTime(new TimeOnly(10, 0), DateTimeKind.Utc);
        var appointmentResponse = await PostAuthorizedAsync(client, therapist.Token, "/api/scheduling/appointments",
            new ScheduleAppointmentRequest(schedulingTherapist.Id, patient!.Id, start, start.AddHours(1)));
        var appointment = await appointmentResponse.Content.ReadFromJsonAsync<AppointmentResponse>();

        var completeResponse = await PostAuthorizedAsync(
            client, therapist.Token, $"/api/scheduling/appointments/{appointment!.Id}/complete", null);
        Assert.Equal(HttpStatusCode.OK, completeResponse.StatusCode);

        // The outbox dispatcher polls every 5s; give it a couple of ticks' worth of headroom
        // rather than a single fixed sleep.
        InvoiceResponse? invoice = null;
        var deadline = DateTime.UtcNow.AddSeconds(15);
        while (DateTime.UtcNow < deadline)
        {
            var listResponse = await client.SendAsync(AuthorizedRequest(HttpMethod.Get, "/api/billing/invoices", admin.Token));
            var invoices = await listResponse.Content.ReadFromJsonAsync<List<InvoiceResponse>>();
            invoice = invoices?.FirstOrDefault(i => i.AppointmentId == appointment.Id);
            if (invoice is not null)
            {
                break;
            }

            await Task.Delay(500);
        }

        Assert.NotNull(invoice);
        Assert.Equal("Draft", invoice!.Status);
        Assert.Equal(150.00m, invoice.Amount);
        Assert.Empty(invoice.Payments);

        // Notifications' AppointmentCompletedHandler runs synchronously inside the same
        // MediatR.Publish call as Billing's handler, so it's already logged by the time the
        // invoice becomes visible above.
        Assert.Contains(factory.LogCapture.Entries, entry =>
            entry.Contains("Follow-up reminder") && entry.Contains(appointment.Id.ToString()));
    }

    [Fact]
    public async Task RecordingFullPayment_MarksInvoicePaid_AndProducesReceiptNotification()
    {
        var client = factory.CreateClient();
        var admin = await RegisterAsync(client, "chain-payment-admin@theraflow.dev", "Chain Payment Admin", "Admin");
        var therapist = await RegisterAsync(client, "chain-payment-therapist@theraflow.dev", "Dr. Chain Payment", "Therapist");

        var therapistResponse = await PostAuthorizedAsync(client, admin.Token, "/api/scheduling/therapists",
            new CreateTherapistRequest("Dr. Chain Payment", "LIC-CHAIN-02", therapist.UserId));
        var schedulingTherapist = await therapistResponse.Content.ReadFromJsonAsync<TherapistResponse>();

        await PostAuthorizedAsync(client, therapist.Token, $"/api/scheduling/therapists/{schedulingTherapist!.Id}/availability",
            new CreateAvailabilityRequest(DayOfWeek.Sunday, new TimeOnly(9, 0), new TimeOnly(17, 0)));

        var patientResponse = await PostAuthorizedAsync(client, therapist.Token, "/api/scheduling/patients",
            new CreatePatientRequest("Chain Payment Patient", new DateOnly(1990, 4, 4), $"{Guid.NewGuid():N}@example.com", null, schedulingTherapist.Id));
        var patient = await patientResponse.Content.ReadFromJsonAsync<PatientResponse>();

        var start = NextDateFor(DayOfWeek.Sunday).ToDateTime(new TimeOnly(10, 0), DateTimeKind.Utc);
        var appointmentResponse = await PostAuthorizedAsync(client, therapist.Token, "/api/scheduling/appointments",
            new ScheduleAppointmentRequest(schedulingTherapist.Id, patient!.Id, start, start.AddHours(1)));
        var appointment = await appointmentResponse.Content.ReadFromJsonAsync<AppointmentResponse>();

        await PostAuthorizedAsync(client, therapist.Token, $"/api/scheduling/appointments/{appointment!.Id}/complete", null);

        InvoiceResponse? invoice = null;
        var deadline = DateTime.UtcNow.AddSeconds(15);
        while (DateTime.UtcNow < deadline)
        {
            var listResponse = await client.SendAsync(AuthorizedRequest(HttpMethod.Get, "/api/billing/invoices", admin.Token));
            var invoices = await listResponse.Content.ReadFromJsonAsync<List<InvoiceResponse>>();
            invoice = invoices?.FirstOrDefault(i => i.AppointmentId == appointment.Id);
            if (invoice is not null)
            {
                break;
            }

            await Task.Delay(500);
        }

        Assert.NotNull(invoice);

        await PostAuthorizedAsync(client, admin.Token, $"/api/billing/invoices/{invoice!.Id}/submit", null);
        var paymentResponse = await PostAuthorizedAsync(client, admin.Token, $"/api/billing/invoices/{invoice.Id}/payments",
            new RecordPaymentRequest(invoice.Amount, TheraFlow.Billing.Domain.PaymentMethod.Card));
        var paidInvoice = await paymentResponse.Content.ReadFromJsonAsync<InvoiceResponse>();

        Assert.Equal("Paid", paidInvoice!.Status);
        Assert.NotNull(paidInvoice.PaidAtUtc);

        var receiptDeadline = DateTime.UtcNow.AddSeconds(15);
        while (DateTime.UtcNow < receiptDeadline &&
               !factory.LogCapture.Entries.Any(e => e.Contains("Payment receipt") && e.Contains(invoice.Id.ToString())))
        {
            await Task.Delay(500);
        }

        Assert.Contains(factory.LogCapture.Entries, entry =>
            entry.Contains("Payment receipt") && entry.Contains(invoice.Id.ToString()));
    }

    // --- helpers ---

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
