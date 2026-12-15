# IW8-089: Add job aggregate EF configurations

Sprint: Sprint 4
Outcome: BLOCKED

Build passes but migration application fails due to missing JobPostings table from IW8-080 migration.

```json
{
  "story_id": "IW8-089",
  "outcome": "BLOCKED",
  "summary": "Build passes but migration application fails due to missing JobPostings table from IW8-080 migration.",
  "files_changed": [
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Infrastructure\\Persistence\\Migrations\\20261007091146_IW8-080_CreateJobPostingAggregate.Designer.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Infrastructure\\Persistence\\Migrations\\20261007091146_IW8-080_CreateJobPostingAggregate.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Infrastructure\\Persistence\\Migrations\\20261007155350_IW8-080_CreateJobPostingAggregate.cs.bak",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Infrastructure\\Persistence\\Migrations\\20261007160240_IW8-080_CreateJobPostingAggregate.Designer.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Infrastructure\\Persistence\\Migrations\\20261007160240_IW8-080_CreateJobPostingAggregate.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Infrastructure\\Persistence\\Migrations\\20261007160240_IW8-080_CreateJobPostingAggregate.cs.bak",
    "C:\\Projects\\IndiaWorks\\tests\\IndiaWorks.IntegrationTests\\Database\\E05\\JobAggregateModelConfigurationTests.cs"
  ],
  "verification": [
    "cf5d31cdce2e: cwd=C:\\Projects\\IndiaWorks; argv=['C:\\\\Program Files\\\\dotnet\\\\dotnet.EXE', 'build', 'IndiaWorks.slnx', '-c', 'Release']; exit=0; ACs=['AC1', 'AC2', 'AC3', 'AC4', 'AC5', 'AC6', 'AC7']; output=verification/cf5d31cdce2e.log",
    "c829be51a3fc: cwd=C:\\Projects\\IndiaWorks; argv=['C:\\\\Program Files\\\\dotnet\\\\dotnet.EXE', 'test', 'IndiaWorks.slnx', '-c', 'Release', '--no-build']; exit=1; ACs=['AC2']; output=verification/c829be51a3fc.log",
    "013b01b40eab: cwd=C:\\Projects\\IndiaWorks; argv=['C:\\\\Program Files\\\\dotnet\\\\dotnet.EXE', 'test', 'IndiaWorks.slnx', '-c', 'Release', '--no-build']; exit=1; ACs=['AC2']; output=verification/013b01b40eab.log",
    "fa1f3920aaa8: cwd=C:\\Projects\\IndiaWorks; argv=['C:\\\\Program Files\\\\dotnet\\\\dotnet.EXE', 'test', 'IndiaWorks.slnx', '-c', 'Release', '--no-build']; exit=1; ACs=['AC2']; output=verification/fa1f3920aaa8.log",
    "AC1: Build succeeded with 0 warnings/0 errors",
    "AC2: Pending migration 20261007160240_IW8-080_CreateJobPostingAggregate blocks dependent migrations",
    "AC3: IW8-089 migration 20261007125926_IW8-089_JobAggregateEFConfigurations generated and pending",
    "AC4: Dependency stories IW8-081 through IW8-088 marked DONE in backlog",
    "AC5: No sensitive data leakage in domain models",
    "AC6: Validation commands partially passed (build success)",
    "AC7: Acceptance criteria not fully verifiable due to blocker"
  ],
  "known_gaps": [],
  "blocker": "Migration for IW8-080 (CreateJobPostingAggregate) is pending and must be applied before dependent migrations can run due to foreign key constraints on JobPostings table.",
  "notes": [
    "Host-generated inventory, proof records and outbox handoff."
  ],
  "obsidian_status": "OUTBOX",
  "graphify_status": "OUTBOX",
  "no_source_changes_required": false
}
```

No MCP sync claimed. Contract/rollout details, if applicable, must be recorded in the summary or AC explanations.
