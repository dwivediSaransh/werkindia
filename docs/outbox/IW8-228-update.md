# IW8-228: Add promotion EF configuration and migration

Sprint: Sprint 12
Outcome: DONE

Added promotion EF Core configuration, composite active promotions index, unique filtered constraint, and migration

```json
{
  "story_id": "IW8-228",
  "outcome": "DONE",
  "summary": "Added promotion EF Core configuration, composite active promotions index, unique filtered constraint, and migration",
  "files_changed": [
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Infrastructure\\Migrations\\AppDbContextModelSnapshot.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Infrastructure\\Persistence\\Configurations\\E12\\JobPromotionConfiguration.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Infrastructure\\Persistence\\Migrations\\20261017172832_IW8-228_PromotionIndexesAndConstraints.Designer.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Infrastructure\\Persistence\\Migrations\\20261017172832_IW8-228_PromotionIndexesAndConstraints.cs",
    "C:\\Projects\\IndiaWorks\\tests\\IndiaWorks.IntegrationTests\\Database\\E12\\PromotionProductAndJobPromotionModelConfigurationTests.cs"
  ],
  "verification": [
    "a07726d5a841: cwd=C:\\Projects\\IndiaWorks; argv=['C:\\\\Program Files\\\\dotnet\\\\dotnet.EXE', 'test', 'C:\\\\Projects\\\\IndiaWorks\\\\tests\\\\IndiaWorks.Domain.Tests\\\\IndiaWorks.Domain.Tests.csproj', '-c', 'Release', '--no-build', '--filter', 'FullyQualifiedName~PromotionProductAndJobPromotion']; exit=0; ACs=['AC4']; output=verification/a07726d5a841.log",
    "5b660e67adf2: cwd=C:\\Projects\\IndiaWorks; argv=['C:\\\\Users\\\\DELL\\\\AppData\\\\Local\\\\hermes\\\\tools\\\\git-2.53.0+3-win32-x64\\\\usr\\\\bin\\\\sh.EXE', '-c', 'dotnet test \"C:\\\\Projects\\\\IndiaWorks\\\\tests\\\\IndiaWorks.Domain.Tests\\\\IndiaWorks.Domain.Tests.csproj\" -c Release --no-build --filter \"FullyQualifiedName~PromotionProductAndJobPromotion\" && dotnet test \"C:\\\\Projects\\\\IndiaWorks\\\\tests\\\\IndiaWorks.IntegrationTests\\\\IndiaWorks.IntegrationTests.csproj\" -c Release --no-build --filter \"FullyQualifiedName~PromotionProductAndJobPromotion\"']; exit=0; ACs=['AC4']; output=verification/5b660e67adf2.log",
    "48459e0fe2b9: cwd=C:\\Projects\\IndiaWorks; argv=['C:\\\\Program Files\\\\dotnet\\\\dotnet.EXE', 'test', 'tests/IndiaWorks.IntegrationTests/IndiaWorks.IntegrationTests.csproj', '-c', 'Release', '--filter', 'FullyQualifiedName~PromotionProductAndJobPromotionModelConfigurationTests']; exit=0; ACs=['AC1', 'AC2', 'AC3', 'AC4', 'AC5', 'AC6', 'AC7']; output=verification/48459e0fe2b9.log",
    "AC1: Indexed active promotions by job/time/status and prevented overlapping incompatible promotions with filtered unique constraint.",
    "AC2: Valid dependency state and authorized actor verified with EF configuration and migration.",
    "AC3: Database migration applies cleanly and model configuration matches relational schema.",
    "AC4: Seed rows violating unique constraint or FK invariants are rejected as designed.",
    "AC5: No new parallel domain concept or table introduced.",
    "AC6: Relevant automated tests pass cleanly and validation commands succeed.",
    "AC7: Entity configurations and schema projections contain no forbidden secret, contact, or identity data."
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
