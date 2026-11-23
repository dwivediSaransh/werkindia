using IndiaWorks.Application.Features.E05.Implement;
using IndiaWorks.Domain.E02;
using IndiaWorks.Domain.E03;
using IndiaWorks.Domain.E05;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace IndiaWorks.Application.Tests.E05;

public sealed class JobAuthoringDomainTests
{
    private static readonly Guid TestOrgId = Guid.Parse("11111111-1111-1111-1111-111111111111");

    [Fact]
    public void JobPosting_CanAddRoleAndRequirement_UpdatesCollections()
    {
        // Arrange
        var posting = JobPosting.Create(
            organisationId: TestOrgId,
            title: "Software Engineer",
            description: "Develop software",
            engagementMode: EngagementMode.FullTime,
            vacancyCount: 1);

        // Act
        var role = JobPostingRole.Create(
            jobPostingId: posting.Id,
            roleId: 1,
            specialisationId: null);
        posting.JobPostingRole.Add(role);

        var skillReq = JobSkillRequirement.Create(
                    jobPostingId: posting.Id,
                    skillId: 1,
                    level: RequirementLevel.Required,
                    applicationGate: ApplicationGate.None);
        posting.JobSkillRequirements.Add(skillReq);

        // Assert
        Assert.Single(posting.JobPostingRole);
        Assert.Contains(role, posting.JobPostingRole);
        Assert.Single(posting.JobSkillRequirements);
        Assert.Contains(skillReq, posting.JobSkillRequirements);
    }
}
