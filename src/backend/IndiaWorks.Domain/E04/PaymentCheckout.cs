namespace IndiaWorks.Domain.E04;

/// <summary>Durable, immutable price quote and provider correlation. No raw customer/provider payloads.</summary>
public sealed class PaymentCheckout
{
    public Guid Id { get; private set; }
    public Guid OrganisationId { get; private set; }
    public Guid PlanVersionId { get; private set; }
    public decimal Amount { get; private set; }
    public string Currency { get; private set; } = "INR";
    public string Status { get; private set; } = "Creating";
    public string? ProviderLinkId { get; private set; }
    public string? ProviderPaymentId { get; private set; }
    public string? CheckoutUrl { get; private set; }
    public string? ErrorCode { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime ExpiresAt { get; private set; }
    public DateTime? PaidAt { get; private set; }
    public byte[] RowVersion { get; private set; } = [];
    private PaymentCheckout() { }
    public static PaymentCheckout Create(Guid organisationId, Guid version, decimal amount, string currency, DateTime now)
    {
        if (organisationId == Guid.Empty || version == Guid.Empty || amount <= 0 || amount > 1000000 || currency != "INR" || decimal.Round(amount, 2) != amount)
            throw new ArgumentException("Invalid checkout quote.");
        return new() { Id = Guid.NewGuid(), OrganisationId = organisationId, PlanVersionId = version, Amount = amount, Currency = currency, CreatedAt = now, ExpiresAt = now.AddHours(1) };
    }
    public void Open(string providerLinkId, string url)
    {
        if (Status != "Creating" || string.IsNullOrWhiteSpace(providerLinkId)) throw new InvalidOperationException("Invalid checkout state.");
        if (!Uri.TryCreate(url, UriKind.Absolute, out var uri) || uri.Scheme != "https" || uri.Host != "rzp.io") throw new ArgumentException("Unexpected checkout URL.");
        ProviderLinkId = providerLinkId; CheckoutUrl = url; Status = "Open";
    }
    public void CreationFailed(string code, bool ambiguous) { if (Status != "Creating") throw new InvalidOperationException(); ErrorCode = code; Status = ambiguous ? "Unknown" : "Failed"; }
    public void CloseUnpaid(bool cancelled = false)
    {
        if (Status != "Open") throw new InvalidOperationException("Only an unpaid open checkout can be closed.");
        Status = cancelled ? "Cancelled" : "Expired";
    }
    public bool MarkPaid(string paymentId, DateTime paidAt)
    {
        if (Status == "Paid") return false;
        if (Status != "Open" || string.IsNullOrWhiteSpace(paymentId)) throw new InvalidOperationException("Checkout cannot be fulfilled.");
        ProviderPaymentId = paymentId; PaidAt = paidAt; Status = "Paid"; return true;
    }
}
