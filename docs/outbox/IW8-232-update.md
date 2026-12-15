# IW8-232: Expose promotion products and promoteJob GraphQL operations

Sprint: Sprint 12
Outcome: DONE

Exposed promotion products query and promoteJob mutation in GraphQL, returning credit cost, schedule, duration, bounded max boost, and current promotion state with full validation and authorization

```json
{
  "story_id": "IW8-232",
  "outcome": "DONE",
  "summary": "Exposed promotion products query and promoteJob mutation in GraphQL, returning credit cost, schedule, duration, bounded max boost, and current promotion state with full validation and authorization",
  "files_changed": [
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Api\\GraphQL\\E12\\ExposeQueries.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Api\\GraphQL\\E12\\ImplementMutations.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Api\\GraphQL\\E12\\Types\\JobPromotionType.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Api\\GraphQL\\E12\\Types\\PromotionProductType.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Api\\GraphQL\\E12\\Types\\PromotionPurchaseActivationInput.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Application\\DependencyInjection.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Infrastructure\\DependencyInjection.cs",
    "C:\\Projects\\IndiaWorks\\tests\\IndiaWorks.Application.Tests\\E12\\ApplyTests.cs",
    "C:\\Projects\\IndiaWorks\\tests\\IndiaWorks.IntegrationTests\\GraphQL\\E12\\ExposeGraphQLTests.cs",
    "C:\\Projects\\IndiaWorks\\tests\\IndiaWorks.IntegrationTests\\IndiaWorks.IntegrationTests.csproj"
  ],
  "verification": [
    "51897720f080: cwd=C:\\Projects\\IndiaWorks; argv=['C:\\\\Program Files\\\\dotnet\\\\dotnet.EXE', 'test', 'tests/IndiaWorks.IntegrationTests/IndiaWorks.IntegrationTests.csproj', '-c', 'Release', '--filter', 'FullyQualifiedName~IndiaWorks.IntegrationTests.GraphQL.E12.ExposeGraphQLTests']; exit=0; ACs=['AC1', 'AC2', 'AC3', 'AC4', 'AC5']; output=verification/51897720f080.log",
    "AC1: Return credit cost, schedule and current promotion state.",
    "AC2: Expose promotion products and promoteJob GraphQL operations execute and persist valid state.",
    "AC3: No new parallel domain concept introduced for existing v7/v9 concepts.",
    "AC4: GraphQL integration tests pass cleanly and validation commands succeed.",
    "AC5: No forbidden secret or PII logged or exposed in GraphQL responses."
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
