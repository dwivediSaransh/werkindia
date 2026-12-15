using System.Text;
using System.Text.Json;
using IndiaWorks.Application.Features.E04.Create;
namespace IndiaWorks.Api.Rest.E04;
public static class RazorpayWebhook
{
    public static async Task<IResult> Receive(HttpRequest request, ICheckoutPaymentProvider provider, ISubscriptionCheckoutStore store, SubscriptionCheckoutService service, CancellationToken ct)
    {
        if (request.ContentLength > 65536) return Results.StatusCode(413);
        var bytes = new byte[65537]; var length = 0;
        while (length < bytes.Length)
        {
            var count = await request.Body.ReadAsync(bytes.AsMemory(length), ct); if (count == 0) break; length += count;
        }
        if (length > 65536) return Results.StatusCode(413);
        string body;
        try { body = new UTF8Encoding(false, true).GetString(bytes, 0, length); }
        catch (DecoderFallbackException) { return Results.BadRequest(new { code = "INVALID_WEBHOOK_ENCODING" }); }
        if (!provider.VerifyWebhook(body, request.Headers["X-Razorpay-Signature"].ToString())) return Results.Unauthorized();
        try
        {
            using var document = JsonDocument.Parse(body); var root = document.RootElement;
            if (root.GetProperty("event").GetString() != "payment_link.paid") return Results.Ok(new { accepted = true });
            var entity = root.GetProperty("payload").GetProperty("payment_link").GetProperty("entity");
            if (!Guid.TryParse(entity.GetProperty("reference_id").GetString(), out var id)) return Results.BadRequest(new { code = "INVALID_CHECKOUT_REFERENCE" });
            var checkout = await store.GetAsync(id, ct);
            if (checkout is null || checkout.ProviderLinkId != entity.GetProperty("id").GetString()) return Results.BadRequest(new { code = "CHECKOUT_NOT_FOUND" });
            var result = await service.ConfirmAsync(checkout.OrganisationId, checkout.Id, ct);
            return result.Success ? Results.Ok(new { accepted = true }) : Results.Json(new { code = result.ErrorCode }, statusCode: 503);
        }
        catch (Exception exception) when (exception is JsonException or System.Collections.Generic.KeyNotFoundException or InvalidOperationException) { return Results.BadRequest(new { code = "INVALID_WEBHOOK" }); }
    }
}
