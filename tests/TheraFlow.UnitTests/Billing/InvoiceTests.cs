using TheraFlow.Billing.Domain;
using TheraFlow.Shared.Exceptions;

namespace TheraFlow.UnitTests.Billing;

public class InvoiceTests
{
    [Fact]
    public void CreateDraft_CreatesInvoiceInDraftStatus()
    {
        var invoice = Invoice.CreateDraft(Guid.NewGuid(), Guid.NewGuid(), 150m);

        Assert.Equal(InvoiceStatus.Draft, invoice.Status);
        Assert.Equal(150m, invoice.Amount);
        Assert.Null(invoice.PaidAtUtc);
        Assert.Empty(invoice.Payments);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-10)]
    public void CreateDraft_ThrowsValidation_WhenAmountNotPositive(decimal amount)
    {
        Assert.Throws<ValidationFailedException>(() => Invoice.CreateDraft(Guid.NewGuid(), Guid.NewGuid(), amount));
    }

    [Fact]
    public void Submit_FromDraft_TransitionsToSubmitted()
    {
        var invoice = Invoice.CreateDraft(Guid.NewGuid(), Guid.NewGuid(), 150m);

        invoice.Submit();

        Assert.Equal(InvoiceStatus.Submitted, invoice.Status);
    }

    [Theory]
    [InlineData(InvoiceStatus.Submitted)]
    [InlineData(InvoiceStatus.Paid)]
    [InlineData(InvoiceStatus.Overdue)]
    public void Submit_FromNonDraftStatus_ThrowsConflict(InvoiceStatus initialStatus)
    {
        var invoice = CreateInvoiceInStatus(initialStatus);

        Assert.Throws<ConflictException>(() => invoice.Submit());
    }

    [Fact]
    public void MarkOverdue_FromSubmitted_TransitionsToOverdue()
    {
        var invoice = Invoice.CreateDraft(Guid.NewGuid(), Guid.NewGuid(), 150m);
        invoice.Submit();

        invoice.MarkOverdue();

        Assert.Equal(InvoiceStatus.Overdue, invoice.Status);
    }

    [Theory]
    [InlineData(InvoiceStatus.Draft)]
    [InlineData(InvoiceStatus.Paid)]
    [InlineData(InvoiceStatus.Overdue)]
    public void MarkOverdue_FromNonSubmittedStatus_ThrowsConflict(InvoiceStatus initialStatus)
    {
        var invoice = CreateInvoiceInStatus(initialStatus);

        Assert.Throws<ConflictException>(() => invoice.MarkOverdue());
    }

    [Fact]
    public void RecordPayment_CoveringFullAmount_MarksInvoicePaid()
    {
        var invoice = Invoice.CreateDraft(Guid.NewGuid(), Guid.NewGuid(), 150m);
        invoice.Submit();
        var beforePayment = DateTimeOffset.UtcNow;

        invoice.RecordPayment(150m, PaymentMethod.Card);

        Assert.Equal(InvoiceStatus.Paid, invoice.Status);
        Assert.NotNull(invoice.PaidAtUtc);
        Assert.True(invoice.PaidAtUtc >= beforePayment);
        Assert.Single(invoice.Payments);
    }

    [Fact]
    public void RecordPayment_FromOverdue_CoveringFullAmount_MarksInvoicePaid()
    {
        var invoice = Invoice.CreateDraft(Guid.NewGuid(), Guid.NewGuid(), 150m);
        invoice.Submit();
        invoice.MarkOverdue();

        invoice.RecordPayment(150m, PaymentMethod.Insurance);

        Assert.Equal(InvoiceStatus.Paid, invoice.Status);
    }

    [Fact]
    public void RecordPayment_PartialAmount_DoesNotChangeStatus()
    {
        var invoice = Invoice.CreateDraft(Guid.NewGuid(), Guid.NewGuid(), 150m);
        invoice.Submit();

        invoice.RecordPayment(50m, PaymentMethod.Cash);

        Assert.Equal(InvoiceStatus.Submitted, invoice.Status);
        Assert.Null(invoice.PaidAtUtc);
        Assert.Single(invoice.Payments);
    }

    [Fact]
    public void RecordPayment_MultiplePartialPayments_SummingToFullAmount_MarksPaid()
    {
        var invoice = Invoice.CreateDraft(Guid.NewGuid(), Guid.NewGuid(), 150m);
        invoice.Submit();

        invoice.RecordPayment(100m, PaymentMethod.Card);
        Assert.Equal(InvoiceStatus.Submitted, invoice.Status);

        invoice.RecordPayment(50m, PaymentMethod.Card);
        Assert.Equal(InvoiceStatus.Paid, invoice.Status);
        Assert.Equal(2, invoice.Payments.Count);
    }

    [Fact]
    public void RecordPayment_OverpaymentStillMarksPaid()
    {
        var invoice = Invoice.CreateDraft(Guid.NewGuid(), Guid.NewGuid(), 150m);
        invoice.Submit();

        invoice.RecordPayment(200m, PaymentMethod.Card);

        Assert.Equal(InvoiceStatus.Paid, invoice.Status);
    }

    [Theory]
    [InlineData(InvoiceStatus.Draft)]
    [InlineData(InvoiceStatus.Paid)]
    public void RecordPayment_FromInvalidStatus_ThrowsConflict(InvoiceStatus initialStatus)
    {
        var invoice = CreateInvoiceInStatus(initialStatus);

        Assert.Throws<ConflictException>(() => invoice.RecordPayment(150m, PaymentMethod.Card));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    public void RecordPayment_ThrowsValidation_WhenAmountNotPositive(decimal amount)
    {
        var invoice = Invoice.CreateDraft(Guid.NewGuid(), Guid.NewGuid(), 150m);
        invoice.Submit();

        Assert.Throws<ValidationFailedException>(() => invoice.RecordPayment(amount, PaymentMethod.Card));
    }

    private static Invoice CreateInvoiceInStatus(InvoiceStatus status)
    {
        var invoice = Invoice.CreateDraft(Guid.NewGuid(), Guid.NewGuid(), 150m);

        switch (status)
        {
            case InvoiceStatus.Draft:
                break;
            case InvoiceStatus.Submitted:
                invoice.Submit();
                break;
            case InvoiceStatus.Overdue:
                invoice.Submit();
                invoice.MarkOverdue();
                break;
            case InvoiceStatus.Paid:
                invoice.Submit();
                invoice.RecordPayment(150m, PaymentMethod.Card);
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(status));
        }

        return invoice;
    }
}
