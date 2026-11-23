using IndiaWorks.Domain.E05;
using Xunit;

namespace IndiaWorks.Domain.Tests.E05;

public sealed class JobInterviewWindowTests
{
    [Fact]
    public void Create_SetsProperties()
    {
        var window = JobInterviewWindow.Create(
            Guid.NewGuid(),
            InterviewType.Virtual,
            new DateOnly(2026, 10, 15),
            windowStartTime: new TimeOnly(9, 0),
            windowEndTime: new TimeOnly(10, 0),
            instructions: "Bring ID",
            addressVisibility: AddressVisibility.OrganisationOnly);

        Assert.NotEqual(default, window.Id);
        Assert.Equal(InterviewType.Virtual, window.InterviewType);
        Assert.Equal(new DateOnly(2026, 10, 15), window.InterviewDate);
        Assert.Equal(new TimeOnly(9, 0), window.WindowStartTime);
        Assert.Equal(new TimeOnly(10, 0), window.WindowEndTime);
        Assert.Equal("Bring ID", window.Instructions);
        Assert.Equal(AddressVisibility.OrganisationOnly, window.AddressVisibility);
        Assert.True(window.CreatedAt != default);
        Assert.Null(window.UpdatedAt);
    }

    [Fact]
    public void Create_DefaultsAddressVisibility()
    {
        var window = JobInterviewWindow.Create(Guid.NewGuid(), InterviewType.InPerson, new DateOnly(2026, 10, 15));

        Assert.Equal(AddressVisibility.OrganisationOnly, window.AddressVisibility);
        Assert.Null(window.Instructions);
        Assert.Null(window.GeographyId);
    }

    [Fact]
    public void Update_SetsProperties()
    {
        var window = JobInterviewWindow.Create(
            Guid.NewGuid(),
            InterviewType.Phone,
            new DateOnly(2026, 10, 15));

        window.Update(
            InterviewType.Hybrid,
            new DateOnly(2026, 11, 20),
            new TimeOnly(14, 0),
            new TimeOnly(15, 0),
            null,
            "123 Main St",
            null,
            null,
            "Updated instructions",
            AddressVisibility.Public);

        Assert.Equal(InterviewType.Hybrid, window.InterviewType);
        Assert.Equal(new DateOnly(2026, 11, 20), window.InterviewDate);
        Assert.Equal(new TimeOnly(14, 0), window.WindowStartTime);
        Assert.Equal("123 Main St", window.AddressLine1);
        Assert.Equal("Updated instructions", window.Instructions);
        Assert.Equal(AddressVisibility.Public, window.AddressVisibility);
        Assert.NotNull(window.UpdatedAt);
    }

    [Fact]
    public void Create_TrimsWhitespace()
    {
        var window = JobInterviewWindow.Create(
            Guid.NewGuid(),
            InterviewType.InPerson,
            new DateOnly(2026, 10, 15),
            addressLine1: "  456 Oak Ave  ",
            instructions: "  trim me  ");

        Assert.Equal("456 Oak Ave", window.AddressLine1);
        Assert.Equal("trim me", window.Instructions);
    }
}