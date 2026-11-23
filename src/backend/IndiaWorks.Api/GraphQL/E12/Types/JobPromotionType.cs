using System;
using IndiaWorks.Domain.E12;
using IndiaWorks.Application.Features.E12.Implement;

namespace IndiaWorks.Api.GraphQL.E12.Types;

public sealed class JobPromotionType
{
    public JobPromotionType(JobPromotionDto dto)
    {
        Id = dto.Id;
        JobPostingId = dto.JobPostingId;
        PromotionProductId = dto.PromotionProductId;
        StartDate = dto.StartDate;
        EndDate = dto.EndDate;
        Status = dto.Status;
    }

    public Guid Id { get; }
    public Guid JobPostingId { get; }
    public Guid PromotionProductId { get; }
    public DateTime StartDate { get; }
    public DateTime EndDate { get; }
    public PromotionStatus Status { get; }
    public DateTime StartsAt => StartDate;
    public DateTime EndsAt => EndDate;
}