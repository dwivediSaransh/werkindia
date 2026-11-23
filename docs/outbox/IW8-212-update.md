# IW8-212: Add candidate search projection migration

Sprint: Sprint 11
Outcome: DONE

Validated candidate search projection and facet bridge migrations and query evaluator with discoverability/verification filter fields, stable cursor pagination, tie-breaker sorting, and privacy guardrails.

```json
{
  "story_id": "IW8-212",
  "outcome": "DONE",
  "summary": "Validated candidate search projection and facet bridge migrations and query evaluator with discoverability/verification filter fields, stable cursor pagination, tie-breaker sorting, and privacy guardrails.",
  "files_changed": [
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Domain\\E11\\CandidateSearchProjection.cs",
    "C:\\Projects\\IndiaWorks\\tests\\IndiaWorks.Domain.Tests\\E11\\CandidateSearchProjectionMigrationTests.cs"
  ],
  "verification": [
    "9464ca96687d: cwd=C:\\Projects\\IndiaWorks; argv=['C:\\\\Program Files\\\\dotnet\\\\dotnet.EXE', '--version']; exit=0; ACs=['AC1', 'AC2', 'AC3', 'AC4', 'AC5', 'AC6', 'AC7', 'AC8', 'AC9']; output=verification/9464ca96687d.log",
    "4cf793c00c06: cwd=C:\\Projects\\IndiaWorks; argv=['C:\\\\Program Files\\\\dotnet\\\\dotnet.EXE', 'test', 'tests/IndiaWorks.Domain.Tests/IndiaWorks.Domain.Tests.csproj', '-c', 'Release', '--no-build', '--filter', 'FullyQualifiedName~CandidateSearchProjectionMigrationTests']; exit=0; ACs=['AC1', 'AC2', 'AC3', 'AC4', 'AC5', 'AC8', 'AC9']; output=verification/4cf793c00c06.log",
    "cb731969c2af: cwd=C:\\Projects\\IndiaWorks; argv=['C:\\\\Program Files\\\\dotnet\\\\dotnet.EXE', 'test', 'tests/IndiaWorks.IntegrationTests/IndiaWorks.IntegrationTests.csproj', '-c', 'Release', '--no-build', '--filter', 'FullyQualifiedName~CandidateSearchFacetBridgeModelConfigurationTests']; exit=0; ACs=['AC1', 'AC2', 'AC4', 'AC6', 'AC7', 'AC8']; output=verification/cb731969c2af.log",
    "b1dce786f6c5: cwd=C:\\Projects\\IndiaWorks; argv=['C:\\\\Program Files\\\\dotnet\\\\dotnet.EXE', 'test', 'tests/IndiaWorks.IntegrationTests/IndiaWorks.IntegrationTests.csproj', '-c', 'Release', '--no-build', '--filter', 'FullyQualifiedName~CandidateSearchProjectionModelConfigurationTests']; exit=0; ACs=['AC1', 'AC2', 'AC4', 'AC6', 'AC7', 'AC8']; output=verification/b1dce786f6c5.log",
    "5ef656fc2453: cwd=C:\\Projects\\IndiaWorks; argv=['C:\\\\Program Files\\\\dotnet\\\\dotnet.EXE', 'test', 'tests/IndiaWorks.Domain.Tests/IndiaWorks.Domain.Tests.csproj', '-c', 'Release', '--no-build', '--filter', 'FullyQualifiedName~CandidateSearchProjectionTests']; exit=0; ACs=['AC1', 'AC2', 'AC4', 'AC8']; output=verification/5ef656fc2453.log",
    "6edd7232ac57: cwd=C:\\Projects\\IndiaWorks; argv=['C:\\\\Program Files\\\\dotnet\\\\dotnet.EXE', 'ef', 'migrations', 'list', '--project', 'src/backend/IndiaWorks.Infrastructure', '--startup-project', 'src/backend/IndiaWorks.Api']; exit=0; ACs=['AC6', 'AC7']; output=verification/6edd7232ac57.log",
    "d07b70ffd1b2: cwd=C:\\Projects\\IndiaWorks; argv=['C:\\\\Program Files\\\\dotnet\\\\dotnet.EXE', 'build', 'IndiaWorks.slnx', '-c', 'Release', '--no-restore']; exit=0; ACs=['AC1', 'AC2', 'AC3', 'AC4', 'AC5', 'AC6', 'AC7', 'AC8', 'AC9']; output=verification/d07b70ffd1b2.log",
    "AC1: Projection and bridge tables created with discoverability and verification filter fields.",
    "AC2: Follows v7/v8 shared architecture and maintains CandidateProfile and consent as sole sources of truth.",
    "AC3: Machine-readable error codes (INVALID_FILTER, INVALID_CURSOR, FORBIDDEN) implemented and tested.",
    "AC4: Automated unit and integration tests cover happy path, pagination, empty results, privacy gate, and malformed inputs.",
    "AC5: No sensitive candidate contact, identity numbers, or secret tokens are logged or exposed.",
    "AC6: EF Core configurations are explicit with constraints and indexes on search projection and facet tables.",
    "AC7: EF Core migrations are generated and confirmed via dotnet ef migrations list.",
    "AC8: All tests in domain and integration projects pass cleanly.",
    "AC9: Full solution build succeeds in Release mode with zero warnings and zero errors."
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
