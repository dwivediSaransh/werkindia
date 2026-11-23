using System;
using IndiaWorks.Domain.E09;
using Xunit;

namespace IndiaWorks.Domain.Tests.E09;

public sealed class SavedJobSearchTests
{
    [Fact]
    public void Create_ValidParameters_SetsPropertiesCorrectly()
    {
        var candidateId = Guid.NewGuid();
        var filterJson = "{\"keywords\":\"React\",\"cities\":[\"Mumbai\"]}";
        var name = "Frontend React in Mumbai";
        var sortCode = "RELEVANCE";
        var isDefault = true;
        var createdAt = DateTime.UtcNow.AddMinutes(-10);

        var search = SavedJobSearch.Create(
            candidateId,
            filterJson,
            name,
            sortCode,
            isDefault,
            filterSchemaVersion: 2,
            createdAt: createdAt);

        Assert.NotEqual(Guid.Empty, search.Id);
        Assert.Equal(candidateId, search.CandidateProfileId);
        Assert.Equal(filterJson, search.FilterJson);
        Assert.Equal(name, search.Name);
        Assert.Equal(sortCode, search.SortCode);
        Assert.True(search.IsDefault);
        Assert.Equal(2, search.FilterSchemaVersion);
        Assert.Equal(createdAt, search.CreatedAt);
        Assert.Equal(createdAt, search.UpdatedAt);
    }

    [Fact]
    public void Create_EmptyCandidateProfileId_ThrowsArgumentException()
    {
        var ex = Assert.Throws<ArgumentException>(() =>
            SavedJobSearch.Create(Guid.Empty, "{\"keywords\":\"Driver\"}"));

        Assert.Contains("CandidateProfileId", ex.Message);
    }

    [Fact]
    public void Create_EmptyFilterJson_ThrowsArgumentException()
    {
        var candidateId = Guid.NewGuid();

        var ex = Assert.Throws<ArgumentException>(() =>
            SavedJobSearch.Create(candidateId, "   "));

        Assert.Contains("FilterJson", ex.Message);
    }

    [Fact]
    public void Update_ValidParameters_UpdatesFilterAndTimestamp()
    {
        var candidateId = Guid.NewGuid();
        var initialDate = DateTime.UtcNow.AddHours(-1);
        var search = SavedJobSearch.Create(
            candidateId,
            "{\"keywords\":\"Driver\"}",
            name: "Initial",
            createdAt: initialDate);

        var updatedFilter = "{\"keywords\":\"Heavy Driver\",\"cities\":[\"Pune\"]}";
        search.Update(updatedFilter, "Updated Name", "DATE_DESC", true);

        Assert.Equal(updatedFilter, search.FilterJson);
        Assert.Equal("Updated Name", search.Name);
        Assert.Equal("DATE_DESC", search.SortCode);
        Assert.True(search.IsDefault);
        Assert.True(search.UpdatedAt >= initialDate);
    }

    [Fact]
    public void Update_EmptyFilterJson_ThrowsArgumentException()
    {
        var candidateId = Guid.NewGuid();
        var search = SavedJobSearch.Create(candidateId, "{\"keywords\":\"Plumber\"}");

        Assert.Throws<ArgumentException>(() =>
            search.Update("", "Name", null, false));
    }

    [Fact]
    public void SetDefault_TogglesDefaultFlag()
    {
        var candidateId = Guid.NewGuid();
        var search = SavedJobSearch.Create(candidateId, "{\"keywords\":\"Chef\"}", isDefault: false);

        search.SetDefault(true);
        Assert.True(search.IsDefault);

        search.SetDefault(false);
        Assert.False(search.IsDefault);
    }

    [Fact]
    public void EqualSort_TieBreakerById_PreservesDeterministicOrder()
    {
        var candidateId = Guid.NewGuid();
        var fixedTime = new DateTime(2026, 10, 14, 12, 0, 0, DateTimeKind.Utc);

        var list = new System.Collections.Generic.List<SavedJobSearch>
        {
            SavedJobSearch.Create(candidateId, "{\"keywords\":\"A\"}", "A", "RELEVANCE", false, 2, fixedTime),
            SavedJobSearch.Create(candidateId, "{\"keywords\":\"B\"}", "B", "RELEVANCE", false, 2, fixedTime),
            SavedJobSearch.Create(candidateId, "{\"keywords\":\"C\"}", "C", "RELEVANCE", false, 2, fixedTime),
        };

        var ordered1 = System.Linq.Enumerable.ToList(System.Linq.Enumerable.ThenBy(
            System.Linq.Enumerable.OrderBy(list, x => x.UpdatedAt),
            x => x.Id));

        var ordered2 = System.Linq.Enumerable.ToList(System.Linq.Enumerable.ThenBy(
            System.Linq.Enumerable.OrderBy(list, x => x.UpdatedAt),
            x => x.Id));

        for (int i = 0; i < ordered1.Count; i++)
        {
            Assert.Equal(ordered1[i].Id, ordered2[i].Id);
        }
    }

    [Fact]
    public void SavedJobSearch_ContainsNoForbiddenSecretOrIdentityFields()
    {
        var properties = typeof(SavedJobSearch).GetProperties();
        var propertyNames = System.Linq.Enumerable.Select(properties, p => p.Name.ToLowerInvariant());

        Assert.DoesNotContain("aadhaar", propertyNames);
        Assert.DoesNotContain("pan", propertyNames);
        Assert.DoesNotContain("phone", propertyNames);
        Assert.DoesNotContain("email", propertyNames);
        Assert.DoesNotContain("password", propertyNames);
    }
}

