using IndiaWorks.Application.Features.E01.Create;
using IndiaWorks.Domain.E01;

namespace IndiaWorks.Application.Features.E01.Implement;

public sealed record FirebasePhoneIdentity(string Subject, string PhoneNumber);
public sealed record FirebasePhoneVerification(FirebasePhoneIdentity? Identity, string? ErrorCode = null);
public interface IFirebasePhoneVerifier
{
    Task<FirebasePhoneVerification> VerifyAsync(string idToken, CancellationToken cancellationToken);
}

/// <summary>Only the verified provider identity determines the account. Clients never supply account/phone claims.</summary>
public sealed class FirebasePhoneSignIn(
    IFirebasePhoneVerifier verifier,
    IAccountRegistrationRepository accounts, CompleteAuthUseCase sessions)
{
    public async Task<CompleteAuthResult> ExecuteAsync(string? idToken, string? requestedPersona, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(idToken) || idToken.Length > 16384) return Fail("VALIDATION_FAILED");
        if (!Enum.TryParse<UserSession.Persona>(requestedPersona, true, out var persona) ||
            persona is not (UserSession.Persona.Candidate or UserSession.Persona.Employer)) return Fail("FORBIDDEN");
        var verification = await verifier.VerifyAsync(idToken, cancellationToken);
        if (verification.Identity is not { } identity) return Fail(verification.ErrorCode ?? "UNAUTHENTICATED");
        if (string.IsNullOrWhiteSpace(identity.Subject) || !System.Text.RegularExpressions.Regex.IsMatch(identity.PhoneNumber, @"^\+91[6-9]\d{9}$"))
            return Fail("UNAUTHENTICATED");
        var account = await accounts.GetOrCreateAsync(identity.PhoneNumber, OtpChannel.Sms, cancellationToken);
        await accounts.MarkVerifiedAsync(account.Id, identity.PhoneNumber, cancellationToken);
        return await sessions.ExecuteAsync(account.Id, account.DisplayName, "FirebasePhone", account.IsNewAccount,
            persona: persona, cancellationToken: cancellationToken);
    }
    private static CompleteAuthResult Fail(string code) => CompleteAuthResult.Fail(code,
        code == "PHONE_AUTH_UNAVAILABLE" ? "Mobile sign-in is not available. Please try again later." : "Mobile verification could not be completed.", Guid.Empty, Guid.Empty);
}
