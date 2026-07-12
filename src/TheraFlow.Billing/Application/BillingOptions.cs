namespace TheraFlow.Billing.Application;

public class BillingOptions
{
    public const string SectionName = "Billing";

    /// <summary>Simple fixed rate applied to every auto-generated session invoice. A portfolio-
    /// scope simplification — a real system would price by CPT code, payer contract, session
    /// length, etc.</summary>
    public required decimal SessionRate { get; set; }
}
