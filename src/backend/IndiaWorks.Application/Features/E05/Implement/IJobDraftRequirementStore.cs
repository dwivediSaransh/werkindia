using IndiaWorks.Domain.E05;

namespace IndiaWorks.Application.Features.E05.Implement;

public interface IJobDraftRequirementStore
{
    Task LoadAsync(JobPosting job, DraftJobRequirementsInput patch, CancellationToken cancellationToken);
    void TrackAdded(object requirement);
}
