# IW8-210: Create CandidateSearchProjection read model

Sprint: Sprint 11
Outcome: DONE

Created CandidateSearchProjection domain entity and read model in E11 with explicit EF Core configuration, generated migration, unit tests, and model configuration integration tests. Projections denormalize professional fields while strictly excluding sensitive contact data (phone/email/Aadhaar/PAN).

```json
{
  "story_id": "IW8-210",
  "outcome": "DONE",
  "summary": "Created CandidateSearchProjection domain entity and read model in E11 with explicit EF Core configuration, generated migration, unit tests, and model configuration integration tests. Projections denormalize professional fields while strictly excluding sensitive contact data (phone/email/Aadhaar/PAN).",
  "files_changed": [
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Domain\\E11\\CandidateSearchProjection.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Infrastructure\\Migrations\\AppDbContextModelSnapshot.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Infrastructure\\Persistence\\AppDbContext.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Infrastructure\\Persistence\\Configurations\\E11\\CandidateSearchProjectionConfiguration.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Infrastructure\\Persistence\\Migrations\\20261014211943_IW8_210_CandidateSearchProjection.Designer.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Infrastructure\\Persistence\\Migrations\\20261014211943_IW8_210_CandidateSearchProjection.cs",
    "C:\\Projects\\IndiaWorks\\tests\\IndiaWorks.Domain.Tests\\E11\\CandidateSearchProjectionTests.cs",
    "C:\\Projects\\IndiaWorks\\tests\\IndiaWorks.IntegrationTests\\Database\\E11\\CandidateSearchProjectionModelConfigurationTests.cs"
  ],
  "verification": [
    "cc3bc82a0570: cwd=C:\\Projects\\IndiaWorks; argv=['C:\\\\Program Files\\\\dotnet\\\\dotnet.EXE', '--version']; exit=0; ACs=['AC1', 'AC2', 'AC3', 'AC4', 'AC5', 'AC6', 'AC7', 'AC8']; output=verification/cc3bc82a0570.log",
    "5770fd96a39a: cwd=C:\\Projects\\IndiaWorks; argv=['C:\\\\Program Files\\\\dotnet\\\\dotnet.EXE', 'test', 'tests/IndiaWorks.Domain.Tests/IndiaWorks.Domain.Tests.csproj', '-c', 'Release', '--no-build', '--filter', 'FullyQualifiedName~CandidateSearchProjectionTests']; exit=0; ACs=['AC1', 'AC2', 'AC3', 'AC4', 'AC5', 'AC6', 'AC8']; output=verification/5770fd96a39a.log",
    "4305b95b3243: cwd=C:\\Projects\\IndiaWorks; argv=['C:\\\\Program Files\\\\dotnet\\\\dotnet.EXE', 'test', 'tests/IndiaWorks.IntegrationTests/IndiaWorks.IntegrationTests.csproj', '-c', 'Release', '--no-build', '--filter', 'FullyQualifiedName~CandidateSearchProjectionModelConfigurationTests']; exit=0; ACs=['AC1', 'AC2', 'AC6', 'AC7', 'AC8']; output=verification/4305b95b3243.log",
    "f188e8f5cbb5: cwd=C:\\Projects\\IndiaWorks; argv=['C:\\\\Program Files\\\\dotnet\\\\dotnet.EXE', 'ef', 'migrations', 'list', '--project', 'src/backend/IndiaWorks.Infrastructure', '--startup-project', 'src/backend/IndiaWorks.Api']; exit=0; ACs=['AC6', 'AC7']; output=verification/f188e8f5cbb5.log",
    "325ed23ac1e4: cwd=C:\\Projects\\IndiaWorks; argv=['C:\\\\Program Files\\\\dotnet\\\\dotnet.EXE', 'build', 'IndiaWorks.slnx', '-c', 'Release', '--no-restore']; exit=0; ACs=['AC1', 'AC2', 'AC3', 'AC4', 'AC5', 'AC6', 'AC7', 'AC8']; output=verification/325ed23ac1e4.log",
    "AC1: CandidateSearchProjection denormalizes professional candidate fields excluding phone, email, Aadhaar, PAN, and identity secrets.",
    "AC2: Aligned with v7/v8 shared architectural patterns and reuses E05/E06 domain types without parallel sources of truth.",
    "AC3: Domain invariants and CandidateSearchErrorCodes use stable codes (VALIDATION_FAILED, FORBIDDEN, INVALID_FILTER, INVALID_CURSOR, CANDIDATE_SEARCH_NOT_ENTITLED).",
    "AC4: Domain unit tests and EF configuration integration tests cover happy path, empty results, sorting tie-breakers, and error/boundary cases.",
    "AC5: No sensitive credentials, tokens, or contacts are stored or logged; verified via reflection and assertions.",
    "AC6: Explicit EF Core model configuration mapped to dbo.CandidateSearchProjections with proper indexes, precisions, and constraints.",
    "AC7: EF Core code-first migration IW8_210_CandidateSearchProjection generated cleanly and listed in migration history.",
    "AC8: All unit and integration tests pass and full solution build succeeds in Release mode."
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
