namespace IndiaWorks.Application.Features.E05.Implement;

public sealed record EmployerJobSummary(Guid Id, string Title, string Status, int? VacancyCount, int ApplicantCount, DateTime CreatedAt, DateTime? UpdatedAt);
