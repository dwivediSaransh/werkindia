using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using HotChocolate;
using HotChocolate.Types;
using IndiaWorks.Application.Features.E09.Implement;
using IndiaWorks.Api.GraphQL.E09.Types;

namespace IndiaWorks.Api.GraphQL.E09;

[ExtendObjectType(OperationTypeNames.Query)]
public sealed class SavedJobQueries
{
    [GraphQLDescription("Returns saved jobs scoped to the specified candidate profile.")]
    public async Task<SavedJobsConnection> MySavedJobs(
        Guid candidateProfileId,
        int? first,
        string? after,
        [Service] SavedJobService savedJobService,
        CancellationToken cancellationToken)
    {
        var result = await savedJobService.GetMySavedJobsAsync(
            candidateProfileId,
            first ?? 20,
            after,
            cancellationToken);

        if (!result.Success)
        {
            throw new GraphQLException(ErrorBuilder.New()
                .SetCode(result.ErrorCode ?? "SAVED_JOBS_ERROR")
                .SetMessage(result.ErrorMessage ?? "Failed to query saved jobs.")
                .Build());
        }

        return new SavedJobsConnection
        {
            Items = result.Items.Select(x => new SavedJobItemType
            {
                CandidateProfileId = x.CandidateProfileId,
                JobPostingId = x.JobPostingId,
                SavedAt = x.SavedAt
            }).ToList(),
            TotalCount = result.TotalCount,
            NextCursor = result.NextCursor
        };
    }

    [GraphQLDescription("Resolves a public job posting by short public code for canonical web and mobile sharing.")]
    public async Task<PublicJobPayload> PublicJob(
        string publicCode,
        [Service] JobLinkService jobLinkService,
        CancellationToken cancellationToken)
    {
        var result = await jobLinkService.ResolvePublicJobAsync(publicCode, cancellationToken);

        return new PublicJobPayload
        {
            Success = result.Success,
            JobPostingId = result.JobPostingId,
            Title = result.Title,
            Slug = result.Slug,
            Status = result.Status,
            IsActive = result.IsActive,
            CanonicalUrl = result.CanonicalUrl,
            ErrorCode = result.ErrorCode,
            ErrorMessage = result.ErrorMessage
        };
    }
}
