# IW8-269: Validate migration from empty database and previous release baseline

Sprint: Sprint 14
Outcome: DONE

Automated migration apply, rollback-script generation, and schema smoke checks in CI pipeline with 5 comprehensive integration tests.

```json
{
  "story_id": "IW8-269",
  "outcome": "DONE",
  "summary": "Automated migration apply, rollback-script generation, and schema smoke checks in CI pipeline with 5 comprehensive integration tests.",
  "files_changed": [
    "C:\\Projects\\IndiaWorks\\pipelines\\github\\workflows\\ci.yml",
    "C:\\Projects\\IndiaWorks\\tests\\IndiaWorks.IntegrationTests\\Database\\E15\\MigrationSmokeAndRollbackTests.cs"
  ],
  "verification": [
    "32c7c31a40b1: cwd=C:\\Projects\\IndiaWorks; argv=['C:\\\\Program Files\\\\dotnet\\\\dotnet.EXE', 'test', 'tests/IndiaWorks.IntegrationTests/IndiaWorks.IntegrationTests.csproj', '--filter', 'FullyQualifiedName~MigrationSmokeAndRollbackTests']; exit=0; ACs=['AC1', 'AC2', 'AC3', 'AC4', 'AC5', 'AC6', 'AC7']; output=verification/32c7c31a40b1.log",
    "AC1: Automated idempotent migration bundle generation, baseline rollback script generation, empty DB apply, and schema smoke check in CI pipeline and test suite.",
    "AC2: Valid dependency state and authorized actor execute schema verification, ensuring all migrations and rollback scripts generate valid DDL.",
    "AC3: Verified start clean SQL Server database applies all migrations through this story to reach the latest migration successfully.",
    "AC4: Verified invalid migration rollback target throws descriptive InvalidOperationException error.",
    "AC5: Follows EF Core and v7/v8 clean architecture, testing with AppDbContextDesignTimeFactory and IMigrator without creating parallel sources of truth.",
    "AC6: Relevant automated tests pass and the story validation commands succeed with 5/5 passing tests in MigrationSmokeAndRollbackTests.",
    "AC7: No sensitive credentials or connection strings are logged; CI pipeline uses sanitized env variables."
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
