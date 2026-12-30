using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using IndiaWorks.Application.Features.E04.Create;
using IndiaWorks.Domain.E04;
using Microsoft.Extensions.Configuration;

namespace IndiaWorks.Infrastructure.Payments.E04;
public sealed class RazorpayCheckoutProvider(HttpClient http, IConfiguration configuration) : ICheckoutPaymentProvider
{
    private IConfigurationSection Options => configuration.GetSection("IndiaWorks:Razorpay");
    private bool ValidBaseUrl => Uri.TryCreate(Options["PublicBaseUrl"], UriKind.Absolute, out var uri) && uri.Scheme == "https" && string.IsNullOrEmpty(uri.UserInfo) && string.IsNullOrEmpty(uri.Query) && string.IsNullOrEmpty(uri.Fragment) && uri.AbsolutePath == "/";
    private bool Configured => ValidBaseUrl && string.Equals(Options["Enabled"], "true", StringComparison.OrdinalIgnoreCase) && !string.IsNullOrWhiteSpace(Options["KeySecret"]) &&
        ((Options["Mode"] == "Live" && string.Equals(Options["AllowLive"], "true", StringComparison.OrdinalIgnoreCase) && Options["KeyId"]?.StartsWith("rzp_live_", StringComparison.Ordinal) == true) ||
         (Options["Mode"] == "Test" && Options["KeyId"]?.StartsWith("rzp_test_", StringComparison.Ordinal) == true));
    private HttpRequestMessage Request(HttpMethod method, string path)
    {
        var request = new HttpRequestMessage(method, "https://api.razorpay.com/v1/" + path);
        request.Headers.Authorization = new AuthenticationHeaderValue("Basic", Convert.ToBase64String(Encoding.UTF8.GetBytes(Options["KeyId"] + ":" + Options["KeySecret"])));
        return request;
    }
    public async Task<PaymentLinkCreation> CreateAsync(PaymentCheckout checkout, CancellationToken ct)
    {
        if (!Configured) return new(false, ErrorCode: "PAYMENT_PROVIDER_NOT_CONFIGURED");
        using var request = Request(HttpMethod.Post, "payment_links");
        request.Content = JsonContent.Create(new
        {
            amount = checked((long)(checkout.Amount * 100)), currency = checkout.Currency,
            accept_partial = false, expire_by = new DateTimeOffset(DateTime.SpecifyKind(checkout.ExpiresAt, DateTimeKind.Utc)).ToUnixTimeSeconds(),
            reference_id = checkout.Id.ToString("N"), description = "IndiaWorks monthly job posting plan",
            callback_url = Options["PublicBaseUrl"]!.TrimEnd('/') + "/employer/billing", callback_method = "get",
            notify = new { sms = false, email = false }, reminder_enable = false,
            notes = new { indiaworks_checkout = checkout.Id.ToString("N") }
        });
        try
        {
            using var response = await http.SendAsync(request, ct);
            if (!response.IsSuccessStatusCode) return new(false, ErrorCode: "CHECKOUT_HTTP_" + (int)response.StatusCode, Ambiguous: (int)response.StatusCode >= 500 || (int)response.StatusCode == 429);
            using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync(ct)); var root = body.RootElement;
            var id = root.GetProperty("id").GetString(); var url = root.GetProperty("short_url").GetString();
            if (id is null || !id.StartsWith("plink_", StringComparison.Ordinal) || !Uri.TryCreate(url, UriKind.Absolute, out var uri) || uri.Scheme != "https" || uri.Host != "rzp.io")
                return new(false, ErrorCode: "CHECKOUT_INVALID_RESPONSE", Ambiguous: true);
            return new(true, id, url);
        }
        catch (Exception exception) when (exception is HttpRequestException or JsonException or InvalidOperationException or KeyNotFoundException or FormatException or OverflowException) { return new(false, ErrorCode: "CHECKOUT_CREATE_UNKNOWN", Ambiguous: true); }
        catch (TaskCanceledException) when (!ct.IsCancellationRequested) { return new(false, ErrorCode: "CHECKOUT_CREATE_UNKNOWN", Ambiguous: true); }
    }
    public async Task<CapturedCheckoutPayment> VerifyCapturedAsync(PaymentCheckout checkout, CancellationToken ct)
    {
        if (!Configured || !ValidId(checkout.ProviderLinkId, "plink_")) return new(false);
        try
        {
            using var request = Request(HttpMethod.Get, "payment_links/" + checkout.ProviderLinkId);
            using var response = await http.SendAsync(request, ct); if (!response.IsSuccessStatusCode) return new(false);
            using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync(ct)); var link = body.RootElement;
            var amount = checked((long)(checkout.Amount * 100));
            if (!MatchesCheckout(link, checkout)) return new(false);
            var status = link.GetProperty("status").GetString();
            if (status is "expired" or "cancelled" && link.GetProperty("amount_paid").GetInt64() == 0) return new(false, TerminalUnpaid: true);
            if (status != "paid" || link.GetProperty("amount_paid").GetInt64() != amount) return new(false);
            var payments = link.GetProperty("payments").EnumerateArray().ToArray();
            if (payments.Length != 1) return new(false);
            var paymentId = payments[0].GetProperty("payment_id").GetString(); if (!ValidId(paymentId, "pay_")) return new(false);
            using var paymentRequest = Request(HttpMethod.Get, "payments/" + paymentId);
            using var paymentResponse = await http.SendAsync(paymentRequest, ct); if (!paymentResponse.IsSuccessStatusCode) return new(false);
            using var paymentBody = JsonDocument.Parse(await paymentResponse.Content.ReadAsStringAsync(ct)); var payment = paymentBody.RootElement;
            if (payment.GetProperty("id").GetString() != paymentId || payment.GetProperty("status").GetString() != "captured" ||
                payment.GetProperty("amount").GetInt64() != amount || payment.GetProperty("currency").GetString() != checkout.Currency) return new(false);
            return new(true, paymentId, DateTimeOffset.FromUnixTimeSeconds(payment.GetProperty("created_at").GetInt64()).UtcDateTime);
        }
        catch (Exception exception) when (exception is HttpRequestException or JsonException or InvalidOperationException or KeyNotFoundException or ArgumentOutOfRangeException or FormatException or OverflowException) { return new(false); }
        catch (TaskCanceledException) when (!ct.IsCancellationRequested) { return new(false); }
    }

    public async Task<CheckoutCancellationState> CancelUnpaidAsync(PaymentCheckout checkout, CancellationToken ct)
    {
        if (!Configured) return CheckoutCancellationState.ProviderUnavailable;
        if (!ValidId(checkout.ProviderLinkId, "plink_")) return CheckoutCancellationState.Unconfirmed;

        var path = "payment_links/" + checkout.ProviderLinkId;
        var initial = await ReadCancellationStateAsync(HttpMethod.Get, path, checkout, ct);
        if (initial != CheckoutCancellationState.Open) return initial;

        var cancellation = await ReadCancellationStateAsync(HttpMethod.Post, path + "/cancel", checkout, ct);
        if (cancellation is CheckoutCancellationState.Cancelled or CheckoutCancellationState.Expired
            or CheckoutCancellationState.PaymentPending)
        {
            return cancellation;
        }

        // A lost response or competing operation may have changed the link. Observe, without retrying the write.
        return await ReadCancellationStateAsync(HttpMethod.Get, path, checkout, ct);
    }

    private async Task<CheckoutCancellationState> ReadCancellationStateAsync(
        HttpMethod method, string path, PaymentCheckout checkout, CancellationToken ct)
    {
        try
        {
            using var request = Request(method, path);
            using var response = await http.SendAsync(request, ct);
            if (!response.IsSuccessStatusCode) return CheckoutCancellationState.Unconfirmed;
            using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync(ct));
            var link = body.RootElement;
            if (!MatchesCheckout(link, checkout)) return CheckoutCancellationState.Unconfirmed;

            var status = link.GetProperty("status").GetString();
            var paid = link.GetProperty("amount_paid").GetInt64();
            if (paid > 0 || status is "paid" or "partially_paid")
                return CheckoutCancellationState.PaymentPending;
            if (paid != 0) return CheckoutCancellationState.Unconfirmed;

            return status switch
            {
                "created" => CheckoutCancellationState.Open,
                "cancelled" => CheckoutCancellationState.Cancelled,
                "expired" => CheckoutCancellationState.Expired,
                _ => CheckoutCancellationState.Unconfirmed,
            };
        }
        catch (Exception exception) when (exception is HttpRequestException or JsonException
            or InvalidOperationException or KeyNotFoundException or FormatException or OverflowException)
        {
            return CheckoutCancellationState.Unconfirmed;
        }
        catch (TaskCanceledException) when (!ct.IsCancellationRequested)
        {
            return CheckoutCancellationState.Unconfirmed;
        }
    }

    private static bool MatchesCheckout(JsonElement link, PaymentCheckout checkout)
        => link.GetProperty("id").GetString() == checkout.ProviderLinkId &&
            link.GetProperty("reference_id").GetString() == checkout.Id.ToString("N") &&
            link.GetProperty("currency").GetString() == checkout.Currency &&
            link.GetProperty("amount").GetInt64() == checked((long)(checkout.Amount * 100));

    public bool VerifyWebhook(string payload, string signature)
    {
        var secret = Options["WebhookSigningSecret"];
        if (!Configured || string.IsNullOrWhiteSpace(secret) || signature.Length != 64 || !signature.All(Uri.IsHexDigit)) return false;
        var expected = HMACSHA256.HashData(Encoding.UTF8.GetBytes(secret), Encoding.UTF8.GetBytes(payload));
        return CryptographicOperations.FixedTimeEquals(expected, Convert.FromHexString(signature));
    }
    private static bool ValidId(string? id, string prefix) => id is { Length: < 100 } && id.StartsWith(prefix, StringComparison.Ordinal) && id.All(c => char.IsAsciiLetterOrDigit(c) || c == '_');
}
