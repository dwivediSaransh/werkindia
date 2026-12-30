using FirebaseAdmin;
using FirebaseAdmin.Auth;
using Google.Apis.Auth.OAuth2;
using IndiaWorks.Application.Features.E01.Implement;
using Newtonsoft.Json.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace IndiaWorks.Infrastructure.Auth;

public sealed class FirebasePhoneVerifier : IFirebasePhoneVerifier, IDisposable
{
    private readonly FirebasePhoneOptions options;
    private readonly FirebaseApp? app;
    private readonly FirebaseAuth? auth;
    public FirebasePhoneVerifier(FirebasePhoneOptions options)
    {
        this.options = options;
        if (!options.Enabled) return;
        try
        {
            using var configuration = JsonDocument.Parse(File.ReadAllText(options.CredentialsFile));
            if (configuration.RootElement.GetProperty("type").GetString() != "service_account" ||
                configuration.RootElement.GetProperty("project_id").GetString() != options.ProjectId)
                throw new InvalidOperationException();
            app = FirebaseApp.Create(new AppOptions
            {
                ProjectId = options.ProjectId,
                Credential = CredentialFactory.FromFile<ServiceAccountCredential>(options.CredentialsFile).ToGoogleCredential()
            }, "JobleuPhone-" + Guid.NewGuid().ToString("N"));
            auth = FirebaseAuth.GetAuth(app);
        }
        catch { throw new InvalidOperationException("Firebase server credentials are invalid or do not match the project."); }
    }
    public async Task<FirebasePhoneVerification> VerifyAsync(string idToken, CancellationToken cancellationToken)
    {
        if (auth is null) return new(null, "PHONE_AUTH_UNAVAILABLE");
        try
        {
            var token = await auth.VerifyIdTokenAsync(idToken, true, cancellationToken);
            var identity = ReadVerifiedClaims(token.Uid, token.Claims, DateTimeOffset.UtcNow);
            if (identity is null) return new(null, "UNAUTHENTICATED");
            var phone = identity.PhoneNumber;
            var user = await auth.GetUserAsync(token.Uid, cancellationToken);
            if (user.Disabled || !string.Equals(user.PhoneNumber, phone, StringComparison.Ordinal)) return new(null, "UNAUTHENTICATED");
            if (options.RestrictRecipients)
            {
                var hash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(phone)));
                if (!options.AllowedPhoneSha256.Contains(hash, StringComparer.OrdinalIgnoreCase)) return new(null, "FORBIDDEN");
            }
            return new(new(token.Uid, phone));
        }
        catch (FirebaseAuthException error)
        {
            return new(null, error.AuthErrorCode is AuthErrorCode.ExpiredIdToken or AuthErrorCode.InvalidIdToken or
                AuthErrorCode.RevokedIdToken or AuthErrorCode.UserNotFound ? "UNAUTHENTICATED" : "PHONE_AUTH_UNAVAILABLE");
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested) { throw; }
        catch { return new(null, "PHONE_AUTH_UNAVAILABLE"); }
    }
    /// <summary>Apply phone/freshness policy only AFTER Admin SDK signature, issuer, audience and revocation validation.</summary>
    public static FirebasePhoneIdentity? ReadVerifiedClaims(string uid, IReadOnlyDictionary<string, object> verifiedClaims, DateTimeOffset clock)
    {
        try
        {
            var claims = JObject.FromObject(verifiedClaims);
            var authenticatedAt = claims["auth_time"]?.Value<long>() ?? 0;
            var now = clock.ToUnixTimeSeconds();
            var phone = claims["phone_number"]?.Value<string>();
            return !string.IsNullOrWhiteSpace(uid) && claims["firebase"]?["tenant"] is null &&
                claims["firebase"]?["sign_in_provider"]?.Value<string>() == "phone" &&
                authenticatedAt >= now - 300 && authenticatedAt <= now + 60 &&
                phone is not null && System.Text.RegularExpressions.Regex.IsMatch(phone, @"^\+91[6-9]\d{9}$")
                ? new(uid, phone) : null;
        }
        catch { return null; }
    }
    public void Dispose() => app?.Delete();
}
