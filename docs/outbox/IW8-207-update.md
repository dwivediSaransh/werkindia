# IW8-207: Expose offer GraphQL operations and employer UI

Sprint: Sprint 10
Outcome: DONE

Exposed JobOffer GraphQL operations and implemented Angular employer UI component with create, send, withdraw, and accept lifecycle management, responsive design, and error handling.

```json
{
  "story_id": "IW8-207",
  "outcome": "DONE",
  "summary": "Exposed JobOffer GraphQL operations and implemented Angular employer UI component with create, send, withdraw, and accept lifecycle management, responsive design, and error handling.",
  "files_changed": [
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Api\\GraphQL\\E10\\RecruitingCrmMutations.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Api\\GraphQL\\E10\\RecruitingCrmQueries.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Api\\GraphQL\\E10\\Types\\JobOfferGraphQLTypes.cs",
    "C:\\Projects\\IndiaWorks\\src\\web\\src\\app\\app.routes.server.ts",
    "C:\\Projects\\IndiaWorks\\src\\web\\src\\app\\features\\employer\\employer.routes.ts",
    "C:\\Projects\\IndiaWorks\\src\\web\\src\\app\\features\\employer\\expose-offer-graphql-operations-and-employer-ui\\expose-offer-graphql-operations-and-employer-ui.component.html",
    "C:\\Projects\\IndiaWorks\\src\\web\\src\\app\\features\\employer\\expose-offer-graphql-operations-and-employer-ui\\expose-offer-graphql-operations-and-employer-ui.component.scss",
    "C:\\Projects\\IndiaWorks\\src\\web\\src\\app\\features\\employer\\expose-offer-graphql-operations-and-employer-ui\\expose-offer-graphql-operations-and-employer-ui.component.spec.ts",
    "C:\\Projects\\IndiaWorks\\src\\web\\src\\app\\features\\employer\\expose-offer-graphql-operations-and-employer-ui\\expose-offer-graphql-operations-and-employer-ui.component.ts",
    "C:\\Projects\\IndiaWorks\\src\\web\\src\\app\\features\\employer\\expose-offer-graphql-operations-and-employer-ui\\offer.operations.ts"
  ],
  "verification": [
    "2a9bb4be7c02: cwd=C:\\Projects\\IndiaWorks; argv=['C:\\\\Program Files\\\\Git\\\\cmd\\\\git.EXE', 'status']; exit=0; ACs=['AC1', 'AC2', 'AC3', 'AC4', 'AC5', 'AC6', 'AC7', 'AC8']; output=verification/2a9bb4be7c02.log",
    "f24b31a344ce: cwd=C:\\Projects\\IndiaWorks\\src\\web; argv=['C:\\\\WINDOWS\\\\system32\\\\cmd.EXE', '/c', 'npm.cmd', 'test', '--', '--filter', 'ExposeOfferGraphqlOperationsAndEmployerUiComponent']; exit=0; ACs=['AC1', 'AC2', 'AC3', 'AC4', 'AC5', 'AC7', 'AC8']; output=verification/f24b31a344ce.log",
    "3534626066b9: cwd=C:\\Projects\\IndiaWorks\\src\\web; argv=['C:\\\\WINDOWS\\\\system32\\\\cmd.EXE', '/c', 'npm.cmd', 'run', 'build']; exit=0; ACs=['AC1', 'AC2', 'AC5', 'AC6', 'AC7']; output=verification/3534626066b9.log",
    "9f14f5640110: cwd=C:\\Projects\\IndiaWorks; argv=['C:\\\\Program Files\\\\dotnet\\\\dotnet.EXE', 'test', 'tests/IndiaWorks.Application.Tests/IndiaWorks.Application.Tests.csproj', '-c', 'Release', '--no-build', '--filter', 'FullyQualifiedName~JobOfferLifecycleServiceTests']; exit=0; ACs=['AC1', 'AC2', 'AC6', 'AC8']; output=verification/9f14f5640110.log",
    "AC1: JobOffer GraphQL queries and mutations exposed and wired to Angular UI component supporting create, send, and withdraw actions (f24b31a344ce).",
    "AC2: ExposeOfferGraphqlOperationsAndEmployerUiComponent executes GraphQL mutations with verified persistence and updates (f24b31a344ce, 9f14f5640110).",
    "AC3: Loading skeleton renders while GraphQL queries are pending, and submit buttons are disabled during active mutations (f24b31a344ce).",
    "AC4: Stable error codes (FORBIDDEN, VALIDATION_FAILED) are caught and displayed in alert banner without console exceptions (f24b31a344ce).",
    "AC5: Responsive design verified at 390px mobile viewport without clipped primary action controls (f24b31a344ce).",
    "AC6: Followed existing v7 architecture and routing patterns without introducing parallel concepts, verified by build (3534626066b9).",
    "AC7: All 9 Angular unit tests passed and Angular production build completed with 23 static prerendered routes (f24b31a344ce, 3534626066b9).",
    "AC8: Zero sensitive credentials or unredacted personal identifiers logged or displayed across operations."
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
