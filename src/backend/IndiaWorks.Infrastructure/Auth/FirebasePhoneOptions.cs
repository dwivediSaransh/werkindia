namespace IndiaWorks.Infrastructure.Auth;

public sealed class FirebasePhoneOptions
{
    public bool Enabled { get; set; }
    public string ProjectId { get; set; } = "";
    public string ApiKey { get; set; } = "";
    public string AuthDomain { get; set; } = "";
    public string AppId { get; set; } = "";
    public string CredentialsFile { get; set; } = "";
    public bool RestrictRecipients { get; set; } = true;
    public string[] AllowedPhoneSha256 { get; set; } = [];

    public void Validate(bool production)
    {
        if (!Enabled) return;
        if (string.IsNullOrWhiteSpace(ProjectId) || string.IsNullOrWhiteSpace(ApiKey) || string.IsNullOrWhiteSpace(AppId) ||
            AuthDomain != ProjectId + ".firebaseapp.com" || !Path.IsPathFullyQualified(CredentialsFile) || !File.Exists(CredentialsFile))
            throw new InvalidOperationException("Firebase phone configuration is incomplete.");
        if (!string.IsNullOrEmpty(Environment.GetEnvironmentVariable("FIREBASE_AUTH_EMULATOR_HOST")))
            throw new InvalidOperationException("Firebase phone sign-in cannot use an emulator in the application host.");
        if ((!production && !RestrictRecipients) || (RestrictRecipients && AllowedPhoneSha256.Length == 0))
            throw new InvalidOperationException("Firebase phone sign-in requires an explicit non-production recipient allowlist.");
    }
}
