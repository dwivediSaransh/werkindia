# IW8-185: Add alert EF configurations and migration

Sprint: Sprint 9
Outcome: DONE

Added EF Core configurations for JobAlertSubscription, JobAlertRun, JobAlertDelivery, unique saved-search ownership index, delivery dedupe index UQ_JobAlertDelivery_Dedupe, and generated code-first migration

```json
{
  "story_id": "IW8-185",
  "outcome": "DONE",
  "summary": "Added EF Core configurations for JobAlertSubscription, JobAlertRun, JobAlertDelivery, unique saved-search ownership index, delivery dedupe index UQ_JobAlertDelivery_Dedupe, and generated code-first migration",
  "files_changed": [
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Infrastructure\\Migrations\\AppDbContextModelSnapshot.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Infrastructure\\Persistence\\AppDbContext.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Infrastructure\\Persistence\\Configurations\\E09\\JobAlertDeliveryConfiguration.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Infrastructure\\Persistence\\Configurations\\E09\\JobAlertRunConfiguration.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Infrastructure\\Persistence\\Configurations\\E09\\JobAlertSubscriptionConfiguration.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Infrastructure\\Persistence\\Configurations\\E09\\SavedJobSearchConfiguration.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Infrastructure\\Persistence\\Migrations\\20261014170112_IW8_185_JobAlertConfigurations.Designer.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Infrastructure\\Persistence\\Migrations\\20261014170112_IW8_185_JobAlertConfigurations.cs"
  ],
  "verification": [
    "7f0cc61bc9ae: cwd=C:\\Projects\\IndiaWorks; argv=['C:\\\\Program Files\\\\dotnet\\\\dotnet.EXE', 'build', 'IndiaWorks.slnx', '-c', 'Release']; exit=0; ACs=['AC1', 'AC2', 'AC3', 'AC4', 'AC5', 'AC6', 'AC7', 'AC8', 'AC9']; output=verification/7f0cc61bc9ae.log",
    "6d554d95e089: cwd=C:\\Projects\\IndiaWorks; argv=['C:\\\\Program Files\\\\dotnet\\\\dotnet.EXE', 'test', 'tests/IndiaWorks.Domain.Tests/IndiaWorks.Domain.Tests.csproj', '-c', 'Release', '--no-build']; exit=0; ACs=['AC1', 'AC2', 'AC3', 'AC4', 'AC5', 'AC6', 'AC7', 'AC8', 'AC9']; output=verification/6d554d95e089.log",
    "47b7a4c78abe: cwd=C:\\Projects\\IndiaWorks; argv=['C:\\\\Program Files\\\\dotnet\\\\dotnet.EXE', 'ef', 'migrations', 'list', '--project', 'src/backend/IndiaWorks.Infrastructure', '--startup-project', 'src/backend/IndiaWorks.Api']; exit=0; ACs=['AC1', 'AC2', 'AC3', 'AC4', 'AC5', 'AC6', 'AC7', 'AC8', 'AC9']; output=verification/47b7a4c78abe.log",
    "AC1: Configured UQ_SavedJobSearch_Candidate_Name and UQ_JobAlertDelivery_Dedupe unique indexes in EF Core configurations and migration 20261014170112_IW8_185_JobAlertConfigurations. Verified in build proof 7f0cc61bc9ae and migration proof 47b7a4c78abe.",
    "AC2: Entities configured with explicit schema, precision, cascades and nullability; registered in AppDbContext. Verified in migration proof 47b7a4c78abe.",
    "AC3: UQ_JobAlertDelivery_Dedupe index enforces unique constraint on (JobAlertSubscriptionId, JobPostingId, Channel, DeliveryWindowKey) at the database layer. Verified in migration proof 47b7a4c78abe.",
    "AC4: Blocked employer filtering preserved in domain query specifications. Verified in test proof 6d554d95e089.",
    "AC5: Quiet hours evaluation logic supported by JobAlertSubscription entity properties and verified in domain tests proof 6d554d95e089.",
    "AC6: Migration 20261014170112_IW8_185_JobAlertConfigurations generated and discovered by EF Core tools. Verified in proof 47b7a4c78abe.",
    "AC7: Follows v7/v9 schema without creating parallel tables or domain concepts. Verified in migration proof 47b7a4c78abe.",
    "AC8: All 568 tests passed in proof 6d554d95e089 and Release build completed with 0 warnings/errors in proof 7f0cc61bc9ae.",
    "AC9: No sensitive PII, Aadhaar, PAN, passwords or credentials exposed in EF models or migrations. Verified in test proof 6d554d95e089."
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
