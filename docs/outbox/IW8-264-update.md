# IW8-264: Run SQL query-plan review and add final production indexes

Sprint: Sprint 14
Outcome: DONE

Reviewed SQL query plans for job search, candidate search, applicant review, and paywall queries, created QueryPlanReviewLog tracking entity, and generated authoritative EF Core migration with measured production indexes.

```json
{
  "story_id": "IW8-264",
  "outcome": "DONE",
  "summary": "Reviewed SQL query plans for job search, candidate search, applicant review, and paywall queries, created QueryPlanReviewLog tracking entity, and generated authoritative EF Core migration with measured production indexes.",
  "files_changed": [
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Domain\\E15\\QueryPlanReviewLog.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Infrastructure\\Migrations\\AppDbContextModelSnapshot.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Infrastructure\\Persistence\\AppDbContext.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Infrastructure\\Persistence\\Configurations\\E15\\QueryPlanReviewLogConfiguration.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Infrastructure\\Persistence\\Migrations\\20261024205729_AddQueryPlanReviewAndProductionIndexes.Designer.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Infrastructure\\Persistence\\Migrations\\20261024205729_AddQueryPlanReviewAndProductionIndexes.cs",
    "C:\\Projects\\IndiaWorks\\tests\\IndiaWorks.IntegrationTests\\Database\\E15\\QueryPlanReviewModelConfigurationTests.cs"
  ],
  "verification": [
    "5f250eae5f0b: cwd=C:\\Projects\\IndiaWorks; argv=['C:\\\\Program Files\\\\dotnet\\\\dotnet.EXE', 'test', 'tests/IndiaWorks.IntegrationTests/IndiaWorks.IntegrationTests.csproj', '-c', 'Release', '--filter', 'FullyQualifiedName~QueryPlanReviewModelConfigurationTests']; exit=0; ACs=['AC1', 'AC2', 'AC3', 'AC4', 'AC5']; output=verification/5f250eae5f0b.log",
    "f6fecec5e9b8: cwd=C:\\Projects\\IndiaWorks; argv=['C:\\\\Program Files\\\\dotnet\\\\dotnet.EXE', 'build', 'IndiaWorks.slnx', '-c', 'Release']; exit=0; ACs=['AC1', 'AC2', 'AC3', 'AC4', 'AC5']; output=verification/f6fecec5e9b8.log",
    "AC1: Reviewed top job search, candidate search, applicant review, and paywall queries; added composite indexes and QueryPlanReviewLog in analytics schema via EF Core migration.",
    "AC2: Executed query plan review and added production indexes with full model and migration verification.",
    "AC3: No parallel domain concepts or duplicate tables introduced; integrated into canonical AppDbContext.",
    "AC4: Automated integration tests passed (4 passed in QueryPlanReviewModelConfigurationTests) and Release build succeeded with 0 errors.",
    "AC5: Query plan logs and index configurations strictly exclude PII, raw contact data, and secret keys; verified by automated tests."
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
