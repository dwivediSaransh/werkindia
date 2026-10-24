# IW8-270: Document backup/restore and production migration runbook

Sprint: Sprint 14
Outcome: DONE

Comprehensive production backup, restore, migration lock, rollback/forward-fix decision matrix, and verification queries documented and verified with automated test suite.

```json
{
  "story_id": "IW8-270",
  "outcome": "DONE",
  "summary": "Comprehensive production backup, restore, migration lock, rollback/forward-fix decision matrix, and verification queries documented and verified with automated test suite.",
  "files_changed": [
    "C:\\Projects\\IndiaWorks\\docs\\implementation\\DATABASE_OPERATIONS.md",
    "C:\\Projects\\IndiaWorks\\docs\\runbooks\\PRODUCTION_MIGRATION_BACKUP_RESTORE_RUNBOOK.md",
    "C:\\Projects\\IndiaWorks\\tests\\IndiaWorks.IntegrationTests\\Database\\E15\\ProductionMigrationRunbookTests.cs"
  ],
  "verification": [
    "bc2eeb4e917b: cwd=C:\\Projects\\IndiaWorks; argv=['C:\\\\Program Files\\\\dotnet\\\\dotnet.EXE', 'test', 'tests/IndiaWorks.IntegrationTests/IndiaWorks.IntegrationTests.csproj', '-c', 'Release', '--filter', 'FullyQualifiedName~ProductionMigrationRunbookTests']; exit=0; ACs=['AC1', 'AC2', 'AC3', 'AC4', 'AC5', 'AC6', 'AC7']; output=verification/bc2eeb4e917b.log",
    "6948a079e652: cwd=C:\\Projects\\IndiaWorks; argv=['C:\\\\Program Files\\\\dotnet\\\\dotnet.EXE', 'build', 'IndiaWorks.slnx', '-c', 'Release']; exit=0; ACs=['AC1', 'AC2', 'AC3', 'AC4', 'AC5', 'AC6', 'AC7']; output=verification/6948a079e652.log",
    "AC1: Documented pre-deploy backup protocol (full snapshot, transaction log), session-scoped migration locking via sp_getapplock, rollback vs forward-fix decision matrix, and post-migration integrity verification queries.",
    "AC2: Verified valid dependency state and execution of backup/restore and production migration runbook with passing integration tests in ProductionMigrationRunbookTests.",
    "AC3: Verified clean database migration generation and script applicability using EF Core idempotent bundle generation and schema mapping checks.",
    "AC4: Verified rollback down-script generation and schema constraint invariants from latest migration to previous baseline.",
    "AC5: Adheres to EF Core code-first migrations and clean architecture; no parallel domain concept or schema authority introduced.",
    "AC6: Relevant automated tests pass with 5/5 passing tests in ProductionMigrationRunbookTests and clean solution Release build.",
    "AC7: Verified runbook contains no raw passwords, connection strings, or sensitive credentials."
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
