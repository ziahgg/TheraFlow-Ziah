using TheraFlow.Shared.Domain;

namespace TheraFlow.Billing.Domain;

/// <summary>
/// A single payment applied toward an invoice. The constructor is internal — the only way to
/// create one is <see cref="Invoice.RecordPayment"/>, which enforces the invoice-status
/// invariants. <see cref="BaseEntity.CreatedAt"/> serves as this payment's PaidAtUtc; there is no
/// separate PaidAtUtc property.
/// </summary>
public class PaymentRecord : BaseEntity
{
    public Guid InvoiceId { get; private set; }

    public decimal Amount { get; private set; }

    public PaymentMethod Method { get; private set; }

    private PaymentRecord()
    {
    }

    internal static PaymentRecord Create(Guid invoiceId, decimal amount, PaymentMethod method) => new()
    {
        InvoiceId = invoiceId,
        Amount = amount,
        Method = method,
    };
}
