using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TheraFlow.Api.Contracts;
using TheraFlow.Api.Identity;
using TheraFlow.Billing.Application;

namespace TheraFlow.Api.Controllers;

/// <summary>Invoices are never created through this API — they're auto-generated from
/// AppointmentCompleted by <c>TheraFlow.Billing.Consumers.AppointmentCompletedHandler</c>. This
/// controller only manages the lifecycle of invoices that already exist.</summary>
[ApiController]
[Route("api/billing")]
[Authorize(Policy = Policies.RequireBillingStaffOrAdmin)]
public class BillingController(BillingService billing) : ControllerBase
{
    [HttpGet("invoices")]
    public async Task<ActionResult<IReadOnlyList<InvoiceResponse>>> ListInvoices(CancellationToken cancellationToken)
    {
        var invoices = await billing.ListAsync(cancellationToken);
        return Ok(invoices.Select(InvoiceResponse.From));
    }

    [HttpGet("invoices/{id:guid}")]
    public async Task<ActionResult<InvoiceResponse>> GetInvoice(Guid id, CancellationToken cancellationToken)
    {
        var invoice = await billing.GetAsync(id, cancellationToken);
        return Ok(InvoiceResponse.From(invoice));
    }

    [HttpPost("invoices/{id:guid}/submit")]
    public async Task<ActionResult<InvoiceResponse>> Submit(Guid id, CancellationToken cancellationToken)
    {
        var invoice = await billing.SubmitAsync(id, cancellationToken);
        return Ok(InvoiceResponse.From(invoice));
    }

    [HttpPost("invoices/{id:guid}/mark-overdue")]
    public async Task<ActionResult<InvoiceResponse>> MarkOverdue(Guid id, CancellationToken cancellationToken)
    {
        var invoice = await billing.MarkOverdueAsync(id, cancellationToken);
        return Ok(InvoiceResponse.From(invoice));
    }

    [HttpPost("invoices/{id:guid}/payments")]
    public async Task<ActionResult<InvoiceResponse>> RecordPayment(
        Guid id, RecordPaymentRequest request, CancellationToken cancellationToken)
    {
        var invoice = await billing.RecordPaymentAsync(id, request.Amount, request.Method, cancellationToken);
        return Ok(InvoiceResponse.From(invoice));
    }
}
