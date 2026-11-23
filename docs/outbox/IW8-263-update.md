# IW8-263: Enable GraphQL cost/depth protection and trusted production settings

Sprint: Sprint 14
Outcome: DONE

Enabled GraphQL cost/depth protection, environment-based introspection policy, and trusted persisted operation readiness.

```json
{
  "story_id": "IW8-263",
  "outcome": "DONE",
  "summary": "Enabled GraphQL cost/depth protection, environment-based introspection policy, and trusted persisted operation readiness.",
  "files_changed": [
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Api\\GraphQL\\E15\\EnableQueries.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Api\\GraphQL\\E15\\Types\\GraphQLProtectionTypes.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Api\\Program.cs",
    "C:\\Projects\\IndiaWorks\\tests\\IndiaWorks.IntegrationTests\\GraphQL\\E15\\EnableGraphQLTests.cs"
  ],
  "verification": [
    "c6ea3e9a8c6e: cwd=C:\\Projects\\IndiaWorks; argv=['C:\\\\Program Files\\\\dotnet\\\\dotnet.EXE', 'test', 'tests/IndiaWorks.IntegrationTests/IndiaWorks.IntegrationTests.csproj', '-c', 'Release', '--filter', 'FullyQualifiedName~E15.EnableGraphQLTests']; exit=0; ACs=['AC1', 'AC2', 'AC3', 'AC4', 'AC5']; output=verification/c6ea3e9a8c6e.log",
    "b1508a4c4bb9: cwd=C:\\Projects\\IndiaWorks; argv=['C:\\\\Program Files\\\\dotnet\\\\dotnet.EXE', 'build', 'IndiaWorks.slnx', '-c', 'Release']; exit=0; ACs=['AC1', 'AC2', 'AC3', 'AC4', 'AC5']; output=verification/b1508a4c4bb9.log",
    "AC1: Configured request cost limits, execution depth limits, introspection policy, and persisted operation readiness in E15; verified via GraphQLProtectionStatus query.",
    "AC2: Executed ValidateTrustedOperation and GraphQLProtectionStatus operations returning expected trusted state and configured protection parameters.",
    "AC3: No parallel domain concepts or database tables introduced; operates within standard modular monolith architecture.",
    "AC4: Automated integration tests passed (4 passed in EnableGraphQLTests) and Release build succeeded with 0 errors.",
    "AC5: Protection payloads and error models strictly exclude credentials, connection strings, and secret keys; verified by unit test."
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
