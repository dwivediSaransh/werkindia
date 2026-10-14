using IndiaWorks.Domain.E14;
using System.Security.Cryptography;
using System.Text;
using Xunit;

namespace IndiaWorks.Domain.Tests.E14;

public sealed class JobAnalyticsEntitiesTests
{
    [Fact]
    public void JobImpression_Create_Success_WithMandatoryFields()
    {
        var jobPostingId = Guid.NewGuid();

        var impression = JobImpression.Create(jobPostingId, JobImpressionSource.Feed);

        Assert.NotEqual(Guid.Empty, impression.Id);
        Assert.Equal(jobPostingId, impression.JobPostingId);
        Assert.Equal(JobImpressionSource.Feed, impression.Source);
        Assert.Null(impression.CandidateProfileId);
        Assert.Null(impression.SessionId);
        Assert.Null(impression.SearchRequestId);
        Assert.Null(impression.Position);
        Assert.Null(impression.PromotionId);
        Assert.True(impression.ImpressedAt <= DateTime.UtcNow);
    }

    [Fact]
    public void JobImpression_Create_Success_WithAllFields()
    {
        var jobPostingId = Guid.NewGuid();
        var candidateProfileId = Guid.NewGuid();
        var sessionId = Guid.NewGuid();
        var searchRequestId = Guid.NewGuid();
        var promotionId = Guid.NewGuid();
        var now = DateTime.UtcNow;

        var impression = JobImpression.Create(
            jobPostingId: jobPostingId,
            source: JobImpressionSource.Search,
            candidateProfileId: candidateProfileId,
            sessionId: sessionId,
            searchRequestId: searchRequestId,
            position: 3,
            promotionId: promotionId,
            impressedAt: now);

        Assert.NotEqual(Guid.Empty, impression.Id);
        Assert.Equal(jobPostingId, impression.JobPostingId);
        Assert.Equal(JobImpressionSource.Search, impression.Source);
        Assert.Equal(candidateProfileId, impression.CandidateProfileId);
        Assert.Equal(sessionId, impression.SessionId);
        Assert.Equal(searchRequestId, impression.SearchRequestId);
        Assert.Equal(3, impression.Position);
        Assert.Equal(promotionId, impression.PromotionId);
        Assert.Equal(now, impression.ImpressedAt);
    }

    [Fact]
    public void JobImpression_Create_EmptyJobPostingId_ThrowsArgumentException()
    {
        Assert.Throws<ArgumentException>(() =>
            JobImpression.Create(Guid.Empty, JobImpressionSource.Feed));
    }

    [Fact]
    public void JobImpression_Create_NegativePosition_ThrowsArgumentOutOfRangeException()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            JobImpression.Create(Guid.NewGuid(), JobImpressionSource.Feed, position: -1));
    }

    [Fact]
    public void JobSearchEvent_Create_Success_WithByteHash()
    {
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes("{\"role\":\"electrician\"}"));

        var searchEvent = JobSearchEvent.Create(hash);

        Assert.NotEqual(Guid.Empty, searchEvent.Id);
        Assert.Equal((short)2, searchEvent.FilterSchemaVersion);
        Assert.Equal(hash, searchEvent.FilterHash);
        Assert.Null(searchEvent.QueryTextHash);
        Assert.Null(searchEvent.CandidateProfileId);
        Assert.Null(searchEvent.SessionId);
        Assert.Null(searchEvent.GeographyId);
        Assert.Null(searchEvent.ResultCount);
        Assert.Null(searchEvent.SortCode);
        Assert.Null(searchEvent.SearchIndexVersion);
        Assert.True(searchEvent.SearchedAt <= DateTime.UtcNow);
    }

    [Fact]
    public void JobSearchEvent_CreateFromFilter_ComputesHashesWithoutPII()
    {
        var filterJson = "{\"role\":\"welder\",\"city\":\"Pune\"}";
        var queryText = "mig welder";
        var candidateProfileId = Guid.NewGuid();
        var sessionId = Guid.NewGuid();
        var geoId = Guid.NewGuid();

        var searchEvent = JobSearchEvent.CreateFromFilter(
            filterJson: filterJson,
            queryText: queryText,
            candidateProfileId: candidateProfileId,
            sessionId: sessionId,
            geographyId: geoId,
            resultCount: 42,
            sortCode: "RELEVANCE",
            searchIndexVersion: "v1.0");

        Assert.NotEqual(Guid.Empty, searchEvent.Id);
        Assert.Equal((short)2, searchEvent.FilterSchemaVersion);
        Assert.Equal(SHA256.HashData(Encoding.UTF8.GetBytes(filterJson)), searchEvent.FilterHash);
        Assert.Equal(SHA256.HashData(Encoding.UTF8.GetBytes("mig welder")), searchEvent.QueryTextHash);
        Assert.Equal(candidateProfileId, searchEvent.CandidateProfileId);
        Assert.Equal(sessionId, searchEvent.SessionId);
        Assert.Equal(geoId, searchEvent.GeographyId);
        Assert.Equal(42, searchEvent.ResultCount);
        Assert.Equal("RELEVANCE", searchEvent.SortCode);
        Assert.Equal("v1.0", searchEvent.SearchIndexVersion);
    }

    [Fact]
    public void JobSearchEvent_Create_NullOrEmptyHash_Throws()
    {
        Assert.Throws<ArgumentNullException>(() =>
            JobSearchEvent.Create(null!));

        Assert.Throws<ArgumentException>(() =>
            JobSearchEvent.Create(Array.Empty<byte>()));
    }

    [Fact]
    public void JobSearchEvent_Create_NegativeResultCount_Throws()
    {
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes("{}"));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            JobSearchEvent.Create(hash, resultCount: -5));
    }

    [Fact]
    public void JobSearchEvent_CreateFromFilter_EmptyJson_Throws()
    {
        Assert.Throws<ArgumentException>(() =>
            JobSearchEvent.CreateFromFilter("   "));
    }
}
