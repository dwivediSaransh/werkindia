using System.Security.Cryptography;
using System.Text;
using IndiaWorks.Application.Features.E01.Create;
using IndiaWorks.Domain.E01;
using IndiaWorks.Infrastructure;
using Microsoft.Extensions.Configuration;

namespace IndiaWorks.Application.Tests.E01;

public sealed class StagingOtpSenderTests
{
    [Theory]
    [InlineData(0, false, true)]
    [InlineData(1, false, true)]
    [InlineData(2, false, false)]
    [InlineData(0, true, false)]
    public async Task ExplicitAllowlistSupportsBothTestersAndRejectsOtherOrMalformedRecipients(int recipient, bool malformed, bool expected)
    {
        var directory = Path.Combine(Path.GetTempPath(), "indiaworks-otp-test-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        var identities = Enumerable.Range(0, 3).Select(_ => Guid.NewGuid().ToString("N") + "@example.invalid").ToArray();
        var hashes = identities.Take(2).Select(value => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value))));
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["IndiaWorks:StagingOtp:Directory"] = directory,
            ["IndiaWorks:StagingOtp:RecipientSha256"] = string.Join(',', hashes) + (malformed ? ",invalid" : "")
        }).Build();
        try
        {
            var code = RandomNumberGenerator.GetInt32(1000000).ToString("D6");
            var result = await new StagingOtpSender(configuration).SendAsync(new(Guid.NewGuid(), OtpPurpose.Login, identities[recipient], OtpChannel.Email, code));
            Assert.Equal(expected, result.Success);
            Assert.Equal(expected ? 1 : 0, Directory.GetFiles(directory).Length);
        }
        finally
        {
            foreach (var file in Directory.GetFiles(directory)) File.Delete(file);
            Directory.Delete(directory);
        }
    }
}
