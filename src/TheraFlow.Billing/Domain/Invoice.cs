using TheraFlow.Shared.Audit;
using TheraFlow.Shared.Domain;
using TheraFlow.Shared.Exceptions;

namespace TheraFlow.Billing.Domain;

/// <summary>
/// Lifecycle: Draft -&gt; Submitted -&gt; Paid, or Submitted -&gt; Overdue -&gt; Paid. Payments accumulate
/// against a Submitted or Overdue invoice; the invoice transitions to Paid the moment the sum of
/// recorded payments reaches <see cref="Amount"/> — a partial payment records normally but leaves
/// the invoice in its current status. <see cref="BaseEntity.CreatedAt"/> serves as this invoice's
/// IssuedAtUtc; there is no separate IssuedAtUtc property.
/// </summary>
public class Invoice : BaseEntity, IPatientRelatedEntity
{
    public Guid AppointmentId { get; private set; }

    public Guid PatientId { get; private set; }

    Guid? IPatientRelatedEntity.PatientId => PatientId;

    public decimal Amount { get; private set; }

    public InvoiceStatus Status { get; private set; }

    public DateTimeOffset? PaidAtUtc { get; private set; }

    private readonly List<PaymentRecord> _payments = [];
    public IReadOnlyList<PaymentRecord> Payments => _payments.AsReadOnly();

    private Invoice()
    {
    }

    public static Invoice CreateDraft(Guid appointmentId, Guid patientId, decimal amount)
    {
        if (amount <= 0)
        {
            throw new ValidationFailedException("Invoice amount must be positive.");
        }

        return new Invoice
        {
            AppointmentId = appointmentId,
            PatientId = patientId,
            Amount = amount,
            Status = InvoiceStatus.Draft,
        };
    }

    public void Submit()
    {
        EnsureStatus(InvoiceStatus.Draft);
        Status = InvoiceStatus.Submitted;
    }

    public void MarkOverdue()
    {
        EnsureStatus(InvoiceStatus.Submitted);
        Status = InvoiceStatus.Overdue;
    }

    /// <summary>Returns the new payment. Check <see cref="Status"/> afterward — it may have just
    /// become Paid as a side effect of this call.</summary>
    public PaymentRecord RecordPayment(decimal amount, PaymentMethod method)
    {
        if (Status is not (InvoiceStatus.Submitted or InvoiceStatus.Overdue))
        {
            throw new ConflictException(
                $"Payments can only be recorded against a Submitted or Overdue invoice; current status is {Status}.");
        }

        if (amount <= 0)
        {
            throw new ValidationFailedException("Payment amount must be positive.");
        }

        var payment = PaymentRecord.Create(Id, amount, method);
        _payments.Add(payment);

        if (_payments.Sum(p => p.Amount) >= Amount)
        {
            Status = InvoiceStatus.Paid;
            PaidAtUtc = DateTimeOffset.UtcNow;
        }

        return payment;
    }

    private void EnsureStatus(InvoiceStatus required)
    {
        if (Status != required)
        {
            throw new ConflictException($"Expected invoice status {required} but it is {Status}.");
        }
    }
}
