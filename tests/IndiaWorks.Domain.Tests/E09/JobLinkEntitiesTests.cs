using System;
using System.Security.Cryptography;
using System.Text;
using IndiaWorks.Domain.E09;
using Xunit;

namespace IndiaWorks.Domain.Tests.E09;

public sealed class JobLinkEntitiesTests
{
    [Fact]
    public void JobPublicLink_Create_ValidParameters_SetsPropertiesCorrectly()
    {
        var jobId = Guid.NewGuid();
        var code = "IND123XYZ";
        var slug = "software-engineer-bangalore";

        var link = JobPublicLink.Create(jobId, code, slug);

        Assert.Equal(jobId, link.JobPostingId);
        Assert.Equal(code, link.PublicCode);
        Assert.Equal(slug, link.Slug);
        Assert.True(link.IsActive);
        Assert.True(link.CreatedAt <= DateTime.UtcNow);
    }

    [Theory]
    [InlineData("driver/job", null)]
    [InlineData(" DRIVER ", "driver/role")]
    [InlineData("DRIVER", ".")]
    public void PublicLink_RejectsInvalidPathSegments(string code, string? slug) =>
        Assert.Throws<ArgumentException>(() => JobPublicLink.Create(Guid.NewGuid(), code, slug));

    [Fact]
    public void PublicLink_RejectsOversizedSegmentsAndRetainsInternationalSlugs()
    {
        var jobId = Guid.NewGuid();
        Assert.Throws<ArgumentException>(() => JobPublicLink.Create(jobId, new string('x', 33)));
        Assert.Throws<ArgumentException>(() => JobPublicLink.Create(jobId, "DRIVER", new string('x', 221)));

        const string slug = "\u091a\u093e\u0932\u0915-\u092e\u0941\u0902\u092c\u0908";
        var link = JobPublicLink.Create(jobId, " DRIVER ", $" {slug} ");
        Assert.Equal("DRIVER", link.PublicCode);
        Assert.Equal(slug, link.Slug);
    }

    [Fact]
    public void JobPublicLink_DeactivateAndActivate_TogglesState()
    {
        var jobId = Guid.NewGuid();
        var link = JobPublicLink.Create(jobId, "CODE99");

        link.Deactivate();
        Assert.False(link.IsActive);

        link.Activate();
        Assert.True(link.IsActive);
    }

    [Fact]
    public void JobPublicLink_Create_EmptyCode_ThrowsArgumentException()
    {
        var jobId = Guid.NewGuid();
        Assert.Throws<ArgumentException>(() => JobPublicLink.Create(jobId, ""));
    }

    [Fact]
    public void JobShareLink_Create_ValidParameters_SetsPropertiesCorrectly()
    {
        var jobId = Guid.NewGuid();
        var candidateId = Guid.NewGuid();
        var channel = "WHATSAPP";
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes("sample-attribution-token"));

        var shareLink = JobShareLink.Create(jobId, channel, hash, candidateId);

        Assert.NotEqual(Guid.Empty, shareLink.Id);
        Assert.Equal(jobId, shareLink.JobPostingId);
        Assert.Equal(candidateId, shareLink.CandidateProfileId);
        Assert.Equal("WHATSAPP", shareLink.Channel);
        Assert.Equal(hash, shareLink.AttributionTokenHash);
        Assert.False(shareLink.IsRevoked);
    }

    [Theory]
    [InlineData(31)]
    [InlineData(33)]
    public void ShareLink_RequiresThePersistedAttributionHashWidth(int length) =>
        Assert.Throws<ArgumentException>(() => JobShareLink.Create(Guid.NewGuid(), "NATIVE", new byte[length]));

    [Fact]
    public void ShareLink_CopiesAttributionBytesAtItsBoundary()
    {
        var source = new byte[32];
        source[0] = 5;

        var link = JobShareLink.Create(Guid.NewGuid(), " WhatsApp ", source);
        source[0] = 9;
        var returned = link.AttributionTokenHash;
        returned[0] = 3;

        Assert.Equal("WHATSAPP", link.Channel);
        Assert.Equal((byte)5, link.AttributionTokenHash[0]);
    }

    [Fact]
    public void JobShareLink_Revoke_MarksAsRevoked()
    {
        var jobId = Guid.NewGuid();
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes("test"));
        var shareLink = JobShareLink.Create(jobId, "NATIVE", hash);

        Assert.False(shareLink.IsRevoked);
        shareLink.Revoke();
        Assert.True(shareLink.IsRevoked);
    }
}
