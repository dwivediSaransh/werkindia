# IW8-244: Create CandidateOrganisationBlock entity

Sprint: Sprint 13
Outcome: DONE

Implemented the candidate-to-organisation safety boundary as a distinct audited domain entity with explicit EF mapping, generated migration, unique pair enforcement, restrictive foreign keys, and focused domain/privacy/SQL Server tests.

```json
{
  "story_id": "IW8-244",
  "outcome": "DONE",
  "summary": "Implemented the candidate-to-organisation safety boundary as a distinct audited domain entity with explicit EF mapping, generated migration, unique pair enforcement, restrictive foreign keys, and focused domain/privacy/SQL Server tests.",
  "files_changed": [
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Domain\\E13\\CandidateOrganisationBlock.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Domain\\E13\\CandidateOrganisationBlockStatus.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Infrastructure\\Migrations\\AppDbContextModelSnapshot.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Infrastructure\\Persistence\\AppDbContext.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Infrastructure\\Persistence\\Configurations\\E13\\CandidateOrganisationBlockConfiguration.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Infrastructure\\Persistence\\Migrations\\20261023192801_CreateCandidateOrganisationBlockEntity.Designer.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Infrastructure\\Persistence\\Migrations\\20261023192801_CreateCandidateOrganisationBlockEntity.cs",
    "C:\\Projects\\IndiaWorks\\tests\\IndiaWorks.Domain.Tests\\E13\\CandidateOrganisationBlockConfigurationPrivacyTests.cs",
    "C:\\Projects\\IndiaWorks\\tests\\IndiaWorks.Domain.Tests\\E13\\CandidateOrganisationBlockTests.cs"
  ],
  "verification": [
    "582fdeef4d0b: cwd=C:\\Projects\\IndiaWorks; argv=['C:\\\\Program Files\\\\dotnet\\\\dotnet.EXE', 'build', 'IndiaWorks.slnx', '-c', 'Release']; exit=0; ACs=['AC6']; output=verification/582fdeef4d0b.log",
    "8e5c0218c40a: cwd=C:\\Projects\\IndiaWorks; argv=['C:\\\\Program Files\\\\dotnet\\\\dotnet.EXE', 'test', 'tests/IndiaWorks.Domain.Tests/IndiaWorks.Domain.Tests.csproj', '-c', 'Release', '--no-build', '--filter', 'FullyQualifiedName~CandidateOrganisationBlock', '--logger', 'console;verbosity=minimal']; exit=0; ACs=['AC1', 'AC5', 'AC6', 'AC7']; output=verification/8e5c0218c40a.log",
    "990868a40f32: cwd=C:\\Projects\\IndiaWorks; argv=['C:\\\\Program Files\\\\dotnet\\\\dotnet.EXE', 'test', 'tests/IndiaWorks.IntegrationTests/IndiaWorks.IntegrationTests.csproj', '-c', 'Release', '--no-build', '--filter', 'FullyQualifiedName~CandidateOrganisationBlockPersistenceTests', '--logger', 'console;verbosity=minimal']; exit=0; ACs=['AC1', 'AC2', 'AC3', 'AC4', 'AC5', 'AC6']; output=verification/990868a40f32.log",
    "fb1f1f2e0373: cwd=C:\\Projects\\IndiaWorks; argv=['C:\\\\Program Files\\\\dotnet\\\\dotnet.EXE', 'ef', 'migrations', 'has-pending-model-changes', '--project', 'src/backend/IndiaWorks.Infrastructure', '--startup-project', 'src/backend/IndiaWorks.Api']; exit=1; ACs=['AC3', 'AC6']; output=verification/fb1f1f2e0373.log",
    "d29f6d755c89: cwd=C:\\Projects\\IndiaWorks; argv=['C:\\\\Program Files\\\\dotnet\\\\dotnet.EXE', 'ef', 'migrations', 'list', '--project', 'src/backend/IndiaWorks.Infrastructure', '--startup-project', 'src/backend/IndiaWorks.Api', '--no-connect']; exit=0; ACs=['AC3', 'AC6']; output=verification/d29f6d755c89.log",
    "AC1: Domain and EF metadata tests prove one unique organisation/candidate boundary carrying initiator, optional reason, status, CreatedAt, and UpdatedAt.",
    "AC2: SQL Server integration test migrated an empty database and persisted a valid CandidateOrganisationBlock for existing candidate, organisation, and initiator records.",
    "AC3: SQL Server integration test successfully applied the complete migration chain through 20261023192801_CreateCandidateOrganisationBlockEntity; EF migrations list includes that migration.",
    "AC4: The SQL Server integration test observed DbUpdateException for both a duplicate organisation/candidate pair and a missing candidate foreign key.",
    "AC5: Focused metadata and privacy tests confirm the approved CandidateOrganisationBlock concept, its three direct relationships, and no parallel API/table concept.",
    "AC6: Release solution build passed; 19 focused domain/privacy tests and 2 focused EF/SQL Server integration tests passed.",
    "AC7: Privacy guards inspect the entity, status, configuration, and migration and found no forbidden secret, contact, identity, or logging surface."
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
