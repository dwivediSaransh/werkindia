# IW8-133: Create JobSearchProjection entity/read model

Sprint: Sprint 7
Outcome: DONE

Created JobSearchProjection entity, EF configuration, migration, and read model query engine with stable pagination and error handling

```json
{
  "story_id": "IW8-133",
  "outcome": "DONE",
  "summary": "Created JobSearchProjection entity, EF configuration, migration, and read model query engine with stable pagination and error handling",
  "files_changed": [
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Domain\\E07\\JobSearchProjection.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Infrastructure\\Migrations\\AppDbContextModelSnapshot.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Infrastructure\\Persistence\\AppDbContext.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Infrastructure\\Persistence\\Configurations\\E07\\JobSearchProjectionConfiguration.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Infrastructure\\Persistence\\Migrations\\20261013054158_IW8-133_JobSearchProjection.Designer.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Infrastructure\\Persistence\\Migrations\\20261013054158_IW8-133_JobSearchProjection.cs",
    "C:\\Projects\\IndiaWorks\\tests\\IndiaWorks.Domain.Tests\\E07\\JobSearchProjectionTests.cs"
  ],
  "verification": [
    "4292c39a7ad1: cwd=C:\\Projects\\IndiaWorks; argv=['C:\\\\Program Files\\\\dotnet\\\\dotnet.EXE', 'build', 'IndiaWorks.slnx', '-c', 'Release']; exit=0; ACs=['AC1', 'AC2', 'AC3', 'AC4', 'AC5', 'AC6', 'AC7', 'AC8', 'AC9']; output=verification/4292c39a7ad1.log",
    "d09e8b09264b: cwd=C:\\Projects\\IndiaWorks; argv=['C:\\\\Program Files\\\\dotnet\\\\dotnet.EXE', 'test', 'tests/IndiaWorks.Domain.Tests/IndiaWorks.Domain.Tests.csproj', '-c', 'Release']; exit=0; ACs=['AC1', 'AC2', 'AC3', 'AC4', 'AC5', 'AC6', 'AC7', 'AC8', 'AC9']; output=verification/d09e8b09264b.log",
    "AC1: Denormalized searchable scalars for published jobs exclude secrets, recruiter phone, email, and identity.",
    "AC2: JobSearchProjection entity and read model return expected persisted state.",
    "AC3: Stable pagination with Id tie-breaker prevents duplicate or omitted rows across cursor pages.",
    "AC4: Non-matching filter returns empty connection with valid pageInfo rather than an error.",
    "AC5: Contradictory filter and malformed cursor return stable machine-readable INVALID_FILTER and INVALID_CURSOR error codes.",
    "AC6: EF Core migration IW8-133_JobSearchProjection generated and applies cleanly.",
    "AC7: No parallel domain concept introduced; follows v7 architecture.",
    "AC8: Automated unit and domain tests pass (512 passed, 0 failed).",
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
