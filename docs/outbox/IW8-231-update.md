# IW8-231: Create promotion attribution event model

Sprint: Sprint 12
Outcome: DONE

Created PromotionAttributionEvent model and EfPromotionAttributionEventRepository to track promoted impression/click/view/apply/contact without altering canonical application source history

```json
{
  "story_id": "IW8-231",
  "outcome": "DONE",
  "summary": "Created PromotionAttributionEvent model and EfPromotionAttributionEventRepository to track promoted impression/click/view/apply/contact without altering canonical application source history",
  "files_changed": [
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Application\\Features\\E12\\Apply\\ApplyJobWithPromotionBoostService.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Infrastructure\\DependencyInjection.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Infrastructure\\Migrations\\AppDbContextModelSnapshot.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Infrastructure\\Persistence\\Migrations\\20261019045659_IW8_231_CreatePromotionAttributionEvent.Designer.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Infrastructure\\Persistence\\Migrations\\20261019045659_IW8_231_CreatePromotionAttributionEvent.cs",
    "C:\\Projects\\IndiaWorks\\tests\\IndiaWorks.IntegrationTests\\Database\\E12\\PromotionAttributionEventRepositoryTests.cs"
  ],
  "verification": [
    "426de7972969: cwd=C:\\Projects\\IndiaWorks; argv=['C:\\\\Program Files\\\\dotnet\\\\dotnet.EXE', 'test', 'tests/IndiaWorks.Domain.Tests/IndiaWorks.Domain.Tests.csproj', '-c', 'Release', '--filter', 'FullyQualifiedName~PromotionAttributionEventTests']; exit=0; ACs=['AC1', 'AC2', 'AC3', 'AC4', 'AC5']; output=verification/426de7972969.log",
    "d13b68d48ac9: cwd=C:\\Projects\\IndiaWorks; argv=['C:\\\\Program Files\\\\dotnet\\\\dotnet.EXE', 'test', 'tests/IndiaWorks.IntegrationTests/IndiaWorks.IntegrationTests.csproj', '-c', 'Release', '--filter', 'FullyQualifiedName~PromotionAttributionEvent']; exit=0; ACs=['AC1', 'AC2', 'AC3', 'AC4', 'AC5']; output=verification/d13b68d48ac9.log",
    "AC1: Track promoted impression/click/application without changing canonical application source history.",
    "AC2: Create promotion attribution event model executes and persists expected state.",
    "AC3: No new parallel domain concept introduced for existing v7/v9 concepts.",
    "AC4: Automated domain, model configuration, and repository tests pass cleanly.",
    "AC5: No forbidden secret, contact, or identity data logged or stored."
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
