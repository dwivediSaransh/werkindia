using System.Net;
using System.Text;
using System.Text.Json;
using System.Security.Cryptography;
using IndiaWorks.Application.Features.E04.Create;
using IndiaWorks.Domain.E04;
using IndiaWorks.Infrastructure.Payments.E04;
using Microsoft.Extensions.Configuration;

namespace IndiaWorks.Application.Tests.E04;
public sealed class RazorpayCheckoutProviderTests
{
    private sealed class Handler(Func<HttpRequestMessage, string> response) : HttpMessageHandler
    {
        public int Calls;
        public HttpStatusCode Status = HttpStatusCode.OK;
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            Calls++; Assert.Equal("api.razorpay.com", request.RequestUri!.Host);
            return Task.FromResult(new HttpResponseMessage(Status) { Content = new StringContent(response(request)) });
        }
    }
    private static IConfiguration Configuration(string mode = "Test", bool allowLive = false) => new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
    {
        ["IndiaWorks:Razorpay:Enabled"] = "true", ["IndiaWorks:Razorpay:PublicBaseUrl"] = "https://example.invalid", ["IndiaWorks:Razorpay:Mode"] = mode,
        ["IndiaWorks:Razorpay:KeyId"] = mode == "Live" ? "rzp_live_synthetic" : "rzp_test_synthetic",
        ["IndiaWorks:Razorpay:KeySecret"] = "synthetic-key", ["IndiaWorks:Razorpay:WebhookSigningSecret"] = "synthetic-webhook",
        ["IndiaWorks:Razorpay:AllowLive"] = allowLive.ToString()
    }).Build();
    [Fact]
    public async Task CreatesOnlyTheServerQuotedAmountWithoutCustomerNotifications()
    {
        var checkout = PaymentCheckout.Create(Guid.NewGuid(), Guid.NewGuid(), 99, "INR", DateTime.UtcNow);
        var handler = new Handler(request =>
        {
            using var json = JsonDocument.Parse(request.Content!.ReadAsStringAsync().GetAwaiter().GetResult());
            Assert.Equal(9900, json.RootElement.GetProperty("amount").GetInt32());
            Assert.Equal(checkout.Id.ToString("N"), json.RootElement.GetProperty("reference_id").GetString());
            Assert.False(json.RootElement.GetProperty("notify").GetProperty("email").GetBoolean());
            return "{\"id\":\"plink_synthetic\",\"short_url\":\"https://rzp.io/rzp/synthetic\"}";
        });
        var result = await new RazorpayCheckoutProvider(new HttpClient(handler), Configuration()).CreateAsync(checkout, default);
        Assert.True(result.Success); Assert.Equal(1, handler.Calls);
    }
    [Fact]
    public async Task LiveCredentialsRequireExplicitAuthorization()
    {
        var handler = new Handler(_ => "{}");
        var result = await new RazorpayCheckoutProvider(new HttpClient(handler), Configuration("Live")).CreateAsync(PaymentCheckout.Create(Guid.NewGuid(), Guid.NewGuid(), 99, "INR", DateTime.UtcNow), default);
        Assert.False(result.Success); Assert.Equal(0, handler.Calls);
    }
    [Theory]
    [InlineData("paid", 9900, "captured", true)]
    [InlineData("created", 9900, "captured", false)]
    [InlineData("paid", 100, "captured", false)]
    [InlineData("paid", 9900, "authorized", false)]
    public async Task RequiresMatchingLinkAmountAndIndependentlyCapturedPayment(string status, int amount, string paymentStatus, bool captured)
    {
        var checkout = PaymentCheckout.Create(Guid.NewGuid(), Guid.NewGuid(), 99, "INR", DateTime.UtcNow);
        checkout.Open("plink_synthetic", "https://rzp.io/rzp/synthetic");
        var handler = new Handler(request => request.RequestUri!.AbsolutePath.Contains("payment_links")
            ? JsonSerializer.Serialize(new { id = "plink_synthetic", status, reference_id = checkout.Id.ToString("N"), currency = "INR", amount, amount_paid = amount, payments = new[] { new { payment_id = "pay_synthetic" } } })
            : JsonSerializer.Serialize(new { id = "pay_synthetic", status = paymentStatus, currency = "INR", amount = 9900, created_at = DateTimeOffset.UtcNow.ToUnixTimeSeconds() }));
        var result = await new RazorpayCheckoutProvider(new HttpClient(handler), Configuration()).VerifyCapturedAsync(checkout, default);
        Assert.Equal(captured, result.Captured);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task CancelsTheVerifiedLinkAndReconcilesALostWriteResponse(bool loseResponse)
    {
        var checkout = OpenCheckout();
        var cancelled = false;
        var writes = 0;
        var handler = new Handler(request =>
        {
            if (request.Method == HttpMethod.Post)
            {
                Assert.Equal("/v1/payment_links/plink_synthetic/cancel", request.RequestUri!.AbsolutePath);
                writes++;
                cancelled = true;
                if (loseResponse) throw new HttpRequestException("Simulated disconnect after cancellation");
            }
            else
            {
                Assert.Equal(HttpMethod.Get, request.Method);
                Assert.Equal("/v1/payment_links/plink_synthetic", request.RequestUri!.AbsolutePath);
            }
            return CancellationLinkResponse(checkout, cancelled ? "cancelled" : "created");
        });
        using var client = new HttpClient(handler);
        var provider = new RazorpayCheckoutProvider(client, Configuration());

        Assert.Equal(CheckoutCancellationState.Cancelled, await provider.CancelUnpaidAsync(checkout, default));
        Assert.Equal(loseResponse ? 3 : 2, handler.Calls);
        Assert.Equal(CheckoutCancellationState.Cancelled, await provider.CancelUnpaidAsync(checkout, default));
        Assert.Equal(1, writes);
    }

    [Theory]
    [InlineData("created", 0, false, CheckoutCancellationState.Unconfirmed)]
    [InlineData("partially_paid", 500, true, CheckoutCancellationState.PaymentPending)]
    [InlineData("expired", 0, true, CheckoutCancellationState.Expired)]
    public async Task DoesNotSendCancellationForMismatchedPaidOrClosedLinks(
        string status, int paid, bool matches, CheckoutCancellationState expected)
    {
        var checkout = OpenCheckout();
        var handler = new Handler(request =>
        {
            Assert.Equal(HttpMethod.Get, request.Method);
            return CancellationLinkResponse(checkout, status, paid, matches);
        });
        using var client = new HttpClient(handler);
        var provider = new RazorpayCheckoutProvider(client, Configuration());

        Assert.Equal(expected, await provider.CancelUnpaidAsync(checkout, default));
        Assert.Equal(1, handler.Calls);
    }

    private static PaymentCheckout OpenCheckout()
    {
        var checkout = PaymentCheckout.Create(Guid.NewGuid(), Guid.NewGuid(), 99, "INR", DateTime.UtcNow);
        checkout.Open("plink_synthetic", "https://rzp.io/rzp/synthetic");
        return checkout;
    }

    private static string CancellationLinkResponse(PaymentCheckout checkout, string status, int paid = 0, bool matches = true)
        => JsonSerializer.Serialize(new
        {
            id = checkout.ProviderLinkId,
            reference_id = (matches ? checkout.Id : Guid.NewGuid()).ToString("N"),
            currency = checkout.Currency,
            amount = 9900,
            amount_paid = paid,
            status,
        });

    [Fact]
    public void VerifiesExactRawWebhookBytes()
    {
        var provider = new RazorpayCheckoutProvider(new HttpClient(new Handler(_ => "{}")), Configuration());
        var body = "{\"event\":\"payment_link.paid\"}";
        var signature = Convert.ToHexString(HMACSHA256.HashData(Encoding.UTF8.GetBytes("synthetic-webhook"), Encoding.UTF8.GetBytes(body)));
        Assert.True(provider.VerifyWebhook(body, signature));
        Assert.False(provider.VerifyWebhook(body + " ", signature));
        Assert.False(provider.VerifyWebhook(body, "invalid"));
    }
}
