namespace IndiaWorks.Application.Features.E01.Create;

public sealed class UnconfiguredOtpSender : IOtpSender
{
    public Task<OtpSendResult> SendAsync(OtpSendRequest request, CancellationToken cancellationToken = default)
        => Task.FromResult(new OtpSendResult(false, "OTP_PROVIDER_NOT_CONFIGURED", DateTime.UtcNow));
}
