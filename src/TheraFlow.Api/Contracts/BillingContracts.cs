using System.ComponentModel.DataAnnotations;
using TheraFlow.Billing.Domain;

namespace TheraFlow.Api.Contracts;

public record RecordPaymentRequest(
    [Required, Range(0.01, double.MaxValue)] decimal Amount,
    [Required] PaymentMethod Method);

public record PaymentRecordResponse(Guid Id, decimal Amount, string Method, DateTimeOffset PaidAtUtc)
{
    public static PaymentRecordResponse From(PaymentRecord p) => new(p.Id, p.Amount, p.Method.ToString(), p.CreatedAt);
}

public record InvoiceResponse(
    Guid Id,
    Guid AppointmentId,
    Guid PatientId,
    decimal Amount,
    string Status,
    DateTimeOffset IssuedAtUtc,
    DateTimeOffset? PaidAtUtc,
    IReadOnlyList<PaymentRecordResponse> Payments)
{
    public static InvoiceResponse From(Invoice i) => new(
        i.Id, i.AppointmentId, i.PatientId, i.Amount, i.Status.ToString(), i.CreatedAt, i.PaidAtUtc,
        [.. i.Payments.Select(PaymentRecordResponse.From)]);
}
