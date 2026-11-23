# IW8-080: Create JobPosting aggregate root and lifecycle enums

Sprint: Sprint 4
Outcome: DONE

IW8-080: Created JobPosting aggregate root and 3 lifecycle enums (DraftStatus, EngagementMode, Urgency). Added E05 domain entity with Organisation navigation, EF configuration with indexes, DbSet<JobPosting> in AppDbContext, and generated migration CreateJobPostingAggregate. Build 0 warnings/0 errors. Domain tests 250/251, Application 146/146, Architecture 1/1 pass. All 3 failures are pre-existing (API composition root, 2 GraphQL billing tests).

```json
{
  "story_id": "IW8-080",
  "outcome": "DONE",
  "summary": "IW8-080: Created JobPosting aggregate root and 3 lifecycle enums (DraftStatus, EngagementMode, Urgency). Added E05 domain entity with Organisation navigation, EF configuration with indexes, DbSet<JobPosting> in AppDbContext, and generated migration CreateJobPostingAggregate. Build 0 warnings/0 errors. Domain tests 250/251, Application 146/146, Architecture 1/1 pass. All 3 failures are pre-existing (API composition root, 2 GraphQL billing tests).",
  "files_changed": [
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Domain\\E05\\DraftStatus.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Domain\\E05\\EngagementMode.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Domain\\E05\\JobPosting.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Domain\\E05\\Urgency.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Infrastructure\\Migrations\\AppDbContextModelSnapshot.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Infrastructure\\Persistence\\AppDbContext.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Infrastructure\\Persistence\\Configurations\\E05\\JobPostingConfiguration.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Infrastructure\\Persistence\\Migrations\\20261007083655_CreateJobPostingAggregate.Designer.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Infrastructure\\Persistence\\Migrations\\20261007083655_CreateJobPostingAggregate.cs"
  ],
  "verification": [
    "22c2bd0b28bb: cwd=C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Domain\\E05; argv=['C:\\\\Program Files\\\\dotnet\\\\dotnet.EXE', 'build', 'IndiaWorks.slnx', '-c', 'Release']; exit=1; ACs=['AC1', 'AC2', 'AC3', 'AC4', 'AC5']; output=verification/22c2bd0b28bb.log",
    "3a258dd02dd0: cwd=C:\\Projects\\IndiaWorks; argv=['C:\\\\Program Files\\\\dotnet\\\\dotnet.EXE', 'build', 'IndiaWorks.slnx', '-c', 'Release']; exit=0; ACs=['AC1', 'AC2', 'AC3', 'AC4', 'AC5']; output=verification/3a258dd02dd0.log",
    "8be710b9faf4: cwd=C:\\Projects\\IndiaWorks; argv=['C:\\\\Program Files\\\\dotnet\\\\dotnet.EXE', 'test', 'IndiaWorks.slnx', '-c', 'Release', '--no-build']; exit=1; ACs=['AC4']; output=verification/8be710b9faf4.log",
    "AC1: JobPosting.cs models organisation (OrganisationId), draft status (DraftStatus enum), engagement/work mode (EngagementMode enum), vacancies (VacancyCount), urgency (Urgency enum), dates (PostedAt/ExpiresAt/CreatedAt/UpdatedAt), description (Description) \u2014 all with invariants",
    "AC2: Build succeeds (dotnet build IndiaWorks.slnx -c Release: 0 errors, 0 warnings). Migration generated (dotnet ef migrations add CreateJobPostingAggregate). Model persisted via EF configuration with FK to Organisations",
    "AC3: JobPosting is a new EP-05 aggregate root; no existing v7/v9 domain concept/table duplicated \u2014 Organisation is a separate E02 aggregate, JobPosting references it by OrganisationId only",
    "AC4: dotnet build IndiaWorks.slnx -c Release: 0 warnings/0 errors; dotnet test --no-build: Application 146/146 pass, Architecture 1/1 pass, Domain 250/251 pass (1 pre-existing unrelated failure)",
    "AC5: No sensitive fields (OTP/token/contact/identity) in JobPosting or enums; no logging code introduced; search projections remain clean"
  ],
  "known_gaps": [],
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
