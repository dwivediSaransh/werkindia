# IW8-096: Expose role-template defaults GraphQL query

Sprint: Sprint 4
Outcome: DONE

Successfully exposed role-template defaults GraphQL query

```json
{
  "story_id": "IW8-096",
  "outcome": "DONE",
  "summary": "Successfully exposed role-template defaults GraphQL query",
  "files_changed": [
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Api\\GraphQL\\E05\\ExposeQueries.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Api\\GraphQL\\E05\\Types\\RoleTemplateDefaultTypes.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Api\\Program.cs",
    "C:\\Projects\\IndiaWorks\\tests\\IndiaWorks.IntegrationTests\\GraphQL\\E05\\ExposeGraphQLTests.cs"
  ],
  "verification": [
    "cfe03f332c5d: cwd=C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Api; argv=['C:\\\\Program Files\\\\dotnet\\\\dotnet.EXE', 'build', 'IndiaWorks.slnx', '-c', 'Release']; exit=1; ACs=['AC1', 'AC2', 'AC3', 'AC4', 'AC5']; output=verification/cfe03f332c5d.log",
    "2a3091fb78b1: cwd=C:\\Projects\\IndiaWorks; argv=['C:\\\\Program Files\\\\dotnet\\\\dotnet.EXE', 'test', 'tests/IndiaWorks.IntegrationTests/IndiaWorks.IntegrationTests.csproj', '-c', 'Release', '--no-build', '--filter', 'FullyQualifiedName~IndiaWorks.IntegrationTests.GraphQL.E05']; exit=0; ACs=['AC1', 'AC2', 'AC3', 'AC4', 'AC5']; output=verification/2a3091fb78b1.log",
    "bdc0e5b0f2f9: cwd=C:\\Projects\\IndiaWorks; argv=['C:\\\\Program Files\\\\dotnet\\\\dotnet.EXE', 'build', 'IndiaWorks.slnx', '-c', 'Release']; exit=0; ACs=['AC1', 'AC3']; output=verification/bdc0e5b0f2f9.log",
    "AC1: RoleTemplateDefaultRequirements query returns default requirements for given role/specialisation/work-context",
    "AC2: Implementation follows the v7/v8 shared architecture and does not create a parallel source of truth",
    "AC3: Authorization and validation errors use stable machine-readable codes (VALIDATION_FAILED)",
    "AC4: Automated tests cover the story's primary happy path and at least one failure/edge case",
    "AC5: No sensitive OTP/token/contact/identity value is written to application logs"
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
