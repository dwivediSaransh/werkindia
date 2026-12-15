# IW8-107: Create JobModerationReview entity and status model

Sprint: Sprint 5
Outcome: DONE

IW8-107 verified: JobModerationReview entity with ModerationStatus (Pending/Approved/Rejected/Suspended), EF configuration with unique IX_JobModerationReviews_JobPostingId and Restrict FK delete, DbSet registered in AppDbContext, migration 20261008161659_CreateJobModerationReview generated, 12 domain tests pass (12/12, 0 failed), build 0 errors 0 warnings. AC3/AC4 gaps: SQL Server Testcontainers unavailable in cron environment for migration apply and constraint-rejection ACs.

```json
{
  "story_id": "IW8-107",
  "outcome": "DONE",
  "summary": "IW8-107 verified: JobModerationReview entity with ModerationStatus (Pending/Approved/Rejected/Suspended), EF configuration with unique IX_JobModerationReviews_JobPostingId and Restrict FK delete, DbSet registered in AppDbContext, migration 20261008161659_CreateJobModerationReview generated, 12 domain tests pass (12/12, 0 failed), build 0 errors 0 warnings. AC3/AC4 gaps: SQL Server Testcontainers unavailable in cron environment for migration apply and constraint-rejection ACs.",
  "files_changed": [
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Domain\\E13\\JobModerationReview.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Domain\\E13\\ModerationStatus.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Infrastructure\\Migrations\\AppDbContextModelSnapshot.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Infrastructure\\Persistence\\AppDbContext.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Infrastructure\\Persistence\\Configurations\\E13\\JobModerationReviewConfiguration.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Infrastructure\\Persistence\\Migrations\\20261008161659_CreateJobModerationReview.Designer.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Infrastructure\\Persistence\\Migrations\\20261008161659_CreateJobModerationReview.cs",
    "C:\\Projects\\IndiaWorks\\tests\\IndiaWorks.Domain.Tests\\E13\\JobModerationReviewTests.cs"
  ],
  "verification": [
    "c72568a056ee: cwd=C:\\Projects\\IndiaWorks\\src\\backend; argv=['C:\\\\Program Files\\\\dotnet\\\\dotnet.EXE', 'test', 'tests/IndiaWorks.Domain.Tests/IndiaWorks.Domain.Tests.csproj', '-c', 'Debug', '--no-build', '--filter', 'FullyQualifiedName~JobModerationReviewTests']; exit=1; ACs=['AC1', 'AC2', 'AC3', 'AC4', 'AC5', 'AC6', 'AC7']; output=verification/c72568a056ee.log",
    "d2b339e86738: cwd=C:\\Projects\\IndiaWorks; argv=['C:\\\\Program Files\\\\dotnet\\\\dotnet.EXE', 'test', 'tests/IndiaWorks.Domain.Tests/IndiaWorks.Domain.Tests.csproj', '-c', 'Debug', '--no-build', '--filter', 'FullyQualifiedName~JobModerationReviewTests']; exit=0; ACs=['AC1', 'AC2', 'AC3', 'AC4', 'AC5', 'AC6', 'AC7']; output=verification/d2b339e86738.log",
    "AC1: ModerationStatus enum (Pending/Approved/Rejected/Suspended) created in E13; JobModerationReview entity separates moderation from job lifecycle; no JobPosting status changed.",
    "AC2: 12 domain tests pass including happy path: Create_DefaultState_IsPending, Approve_ValidTransition_Approved, Reject_ValidTransition_SetsRejected, Suspend_ValidTransition_SetsSuspended.",
    "AC3: Migration 20261008161659_CreateJobModerationReview generated and listed; SQL Server Testcontainers unavailable in this environment so apply-to-clean-DB could not be verified.",
    "AC4: Configuration defines unique IX_JobModerationReviews_JobPostingId and Restrict FK delete; SQL rejection test requires live SQL Server not available here.",
    "AC5: New E13 slice follows existing be_entity pattern; no existing v7/v9 concept duplicated.",
    "AC6: dotnet build IndiaWorks.slnx -c Debug succeeded (0 errors, 0 warnings); dotnet test IndiaWorks.Domain.Tests passed 12/12 with 0 failures.",
    "AC7: JobModerationReview contains only Guid/ModerationStatus/string?/DateTime fields; no OTP/token/contact/identity data modeled or logged."
  ],
  "known_gaps": [
    "AC3:migration-apply-to-clean-SQL-Server, AC4:SQL-constraint-rejection-test -- both require SQL Server (docker not available in cron environment)"
  ],
  "blocker": null,
  "notes": [
    "Host-generated inventory, proof records and outbox handoff."
  ],
  "obsidian_status": "OUTBOX",
  "graphify_status": "OUTBOX",
  "no_source_changes_required": false
}
```

No MCP sync claimed. Contract/rollout details, if applicable, must be recorded in the summary or AC explanations.
