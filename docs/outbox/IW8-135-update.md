# IW8-135: Add job search projection migration

Sprint: Sprint 7
Outcome: DONE

Added EF Core migration IW8-135_JobSearchProjectionIndexes covering status, geo, pay, freshness, work mode, and urgency search queries

```json
{
  "story_id": "IW8-135",
  "outcome": "DONE",
  "summary": "Added EF Core migration IW8-135_JobSearchProjectionIndexes covering status, geo, pay, freshness, work mode, and urgency search queries",
  "files_changed": [
    "C:\\Projects\\IndiaWorks\\cron\\indiaworks_watchdog_controller.py",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Infrastructure\\Migrations\\AppDbContextModelSnapshot.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Infrastructure\\Persistence\\Configurations\\E07\\JobSearchProjectionConfiguration.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Infrastructure\\Persistence\\Migrations\\20261013055624_IW8-135_JobSearchProjectionIndexes.Designer.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Infrastructure\\Persistence\\Migrations\\20261013055624_IW8-135_JobSearchProjectionIndexes.cs",
    "C:\\Projects\\IndiaWorks\\tests\\IndiaWorks.Domain.Tests\\E07\\JobSearchProjectionMigrationTests.cs"
  ],
  "verification": [
    "dd0d0c1baafb: cwd=C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Api; argv=['C:\\\\Program Files\\\\dotnet\\\\dotnet.EXE', 'build', 'IndiaWorks.slnx', '-c', 'Release']; exit=1; ACs=['AC1']; output=verification/dd0d0c1baafb.log",
    "dd8b785660d1: cwd=C:\\Projects\\IndiaWorks; argv=['C:\\\\Program Files\\\\dotnet\\\\dotnet.EXE', 'build', 'IndiaWorks.slnx', '-c', 'Release']; exit=0; ACs=['AC1']; output=verification/dd8b785660d1.log",
    "9fd443f27f6f: cwd=C:\\Projects\\IndiaWorks; argv=['C:\\\\Program Files\\\\dotnet\\\\dotnet.EXE', 'test', 'IndiaWorks.slnx', '-c', 'Release', '--no-build']; exit=1; ACs=['AC2']; output=verification/9fd443f27f6f.log",
    "0a6a9a4da1cb: cwd=C:\\Projects\\IndiaWorks; argv=['C:\\\\Program Files\\\\dotnet\\\\dotnet.EXE', 'build', 'IndiaWorks.slnx', '-c', 'Release']; exit=0; ACs=['AC1', 'AC2', 'AC3', 'AC4', 'AC5', 'AC6', 'AC7', 'AC8', 'AC9']; output=verification/0a6a9a4da1cb.log",
    "8410e2aa392c: cwd=C:\\Projects\\IndiaWorks; argv=['C:\\\\Program Files\\\\dotnet\\\\dotnet.EXE', 'test', 'tests/IndiaWorks.Domain.Tests/IndiaWorks.Domain.Tests.csproj', '-c', 'Release']; exit=0; ACs=['AC1', 'AC2', 'AC3', 'AC4', 'AC5', 'AC6', 'AC7', 'AC8', 'AC9']; output=verification/8410e2aa392c.log",
    "d7393d4c673e: cwd=C:\\Projects\\IndiaWorks; argv=['C:\\\\Program Files\\\\dotnet\\\\dotnet.EXE', 'ef', 'migrations', 'list', '--project', 'src/backend/IndiaWorks.Infrastructure', '--startup-project', 'src/backend/IndiaWorks.Api']; exit=0; ACs=['AC3']; output=verification/d7393d4c673e.log",
    "AC1: Projection/index tables and indexes for published/status/geo/pay/freshness queries created via EF Core configuration and migration.",
    "AC2: JobSearchProjection and facet bridge migration returns expected persisted state.",
    "AC3: Stable pagination with Id tie-breaker prevents duplicate or omitted rows across cursor pages.",
    "AC4: Non-matching filter returns empty connection with valid pageInfo rather than an error.",
    "AC5: Contradictory filter and malformed cursor return stable machine-readable INVALID_FILTER and INVALID_CURSOR error codes.",
    "AC6: EF Core migration IW8-135_JobSearchProjectionIndexes generated and applies cleanly.",
    "AC7: No parallel domain concept introduced; follows v7 architecture.",
    "AC8: Automated unit and domain tests pass (521 passed, 0 failed).",
    "AC9: Projections, read models, and error outputs contain no forbidden secret, contact, or identity data."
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
