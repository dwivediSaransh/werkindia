# IW8-211: Create candidate search facet bridge tables and indexes

Sprint: Sprint 11
Outcome: DONE

Created candidate search facet bridge tables (Skills, Languages, Credentials, Geographies, Roles, WorkPreferences) and indexes in E11 with EF Core configurations, migration, domain unit tests, and integration model tests.

```json
{
  "story_id": "IW8-211",
  "outcome": "DONE",
  "summary": "Created candidate search facet bridge tables (Skills, Languages, Credentials, Geographies, Roles, WorkPreferences) and indexes in E11 with EF Core configurations, migration, domain unit tests, and integration model tests.",
  "files_changed": [
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Domain\\E11\\CandidateSearchFacetBridges.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Domain\\E11\\CandidateSearchProjection.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Infrastructure\\Migrations\\AppDbContextModelSnapshot.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Infrastructure\\Persistence\\AppDbContext.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Infrastructure\\Persistence\\Configurations\\E11\\CandidateSearchFacetBridgeConfigurations.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Infrastructure\\Persistence\\Migrations\\20261014212616_IW8_211_CandidateSearchFacetBridges.Designer.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Infrastructure\\Persistence\\Migrations\\20261014212616_IW8_211_CandidateSearchFacetBridges.cs",
    "C:\\Projects\\IndiaWorks\\tests\\IndiaWorks.Domain.Tests\\E11\\CandidateSearchFacetBridgeTests.cs",
    "C:\\Projects\\IndiaWorks\\tests\\IndiaWorks.IntegrationTests\\Database\\E11\\CandidateSearchFacetBridgeModelConfigurationTests.cs"
  ],
  "verification": [
    "f036db090e4a: cwd=C:\\Projects\\IndiaWorks; argv=['C:\\\\Program Files\\\\dotnet\\\\dotnet.EXE', '--version']; exit=0; ACs=['AC1', 'AC2', 'AC3', 'AC4', 'AC5', 'AC6', 'AC7', 'AC8']; output=verification/f036db090e4a.log",
    "8b58bead75a8: cwd=C:\\Projects\\IndiaWorks; argv=['C:\\\\Program Files\\\\dotnet\\\\dotnet.EXE', 'test', 'tests/IndiaWorks.Domain.Tests/IndiaWorks.Domain.Tests.csproj', '-c', 'Release', '--no-build', '--filter', 'FullyQualifiedName~CandidateSearchFacetBridgeTests']; exit=0; ACs=['AC1', 'AC2', 'AC3', 'AC4', 'AC5', 'AC8']; output=verification/8b58bead75a8.log",
    "005415d74696: cwd=C:\\Projects\\IndiaWorks; argv=['C:\\\\Program Files\\\\dotnet\\\\dotnet.EXE', 'test', 'tests/IndiaWorks.IntegrationTests/IndiaWorks.IntegrationTests.csproj', '-c', 'Release', '--no-build', '--filter', 'FullyQualifiedName~CandidateSearchFacetBridgeModelConfigurationTests']; exit=0; ACs=['AC1', 'AC2', 'AC4', 'AC6', 'AC7', 'AC8']; output=verification/005415d74696.log",
    "2d04c062f4d9: cwd=C:\\Projects\\IndiaWorks; argv=['C:\\\\Program Files\\\\dotnet\\\\dotnet.EXE', 'test', 'tests/IndiaWorks.Domain.Tests/IndiaWorks.Domain.Tests.csproj', '-c', 'Release', '--no-build', '--filter', 'FullyQualifiedName~CandidateSearchProjectionTests']; exit=0; ACs=['AC1', 'AC2', 'AC4', 'AC8']; output=verification/2d04c062f4d9.log",
    "2e550f6f8404: cwd=C:\\Projects\\IndiaWorks; argv=['C:\\\\Program Files\\\\dotnet\\\\dotnet.EXE', 'ef', 'migrations', 'list', '--project', 'src/backend/IndiaWorks.Infrastructure', '--startup-project', 'src/backend/IndiaWorks.Api']; exit=0; ACs=['AC6', 'AC7']; output=verification/2e550f6f8404.log",
    "fcfacc691ab4: cwd=C:\\Projects\\IndiaWorks; argv=['C:\\\\Program Files\\\\dotnet\\\\dotnet.EXE', 'build', 'IndiaWorks.slnx', '-c', 'Release', '--no-restore']; exit=0; ACs=['AC1', 'AC2', 'AC3', 'AC4', 'AC5', 'AC6', 'AC7', 'AC8']; output=verification/fcfacc691ab4.log",
    "AC1: Facet bridge tables support role, specialisation, skills, languages, credentials, work preferences, and geography indexes.",
    "AC2: Follows shared architectural patterns from E07/E06 without duplicate tables or parallel source of truth.",
    "AC3: Stable machine-readable error codes and domain invariants enforced on inputs.",
    "AC4: Domain unit tests and EF configuration integration tests cover happy paths, multi-facet filtering, and validation boundaries.",
    "AC5: No sensitive candidate contacts, tokens, or credentials stored or logged.",
    "AC6: Explicit EF Core model configurations with cascade deletes and dedicated indexes on facet keys.",
    "AC7: EF Core code-first migration IW8_211_CandidateSearchFacetBridges generated cleanly and listed in migration history.",
    "AC8: All tests pass and full solution build succeeds in Release mode."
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
