# IW8-195: Expose jobApplicantsV7 GraphQL connection

Sprint: Sprint 10
Outcome: DONE

Exposed jobApplicantsV7 GraphQL connection with cursor pagination, filtering by application status and relationship stage, candidate access status resolution, and strict candidate masking

```json
{
  "story_id": "IW8-195",
  "outcome": "DONE",
  "summary": "Exposed jobApplicantsV7 GraphQL connection with cursor pagination, filtering by application status and relationship stage, candidate access status resolution, and strict candidate masking",
  "files_changed": [
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Api\\GraphQL\\E10\\ExposeQueries.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Api\\Program.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Application\\Features\\E10\\Implement\\IJobApplicantsQueryRepository.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Application\\Features\\E10\\Implement\\JobApplicantsQueryModels.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Application\\Features\\E10\\Implement\\JobApplicantsQueryService.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Infrastructure\\Persistence\\Repositories\\E10\\EfJobApplicantsQueryRepository.cs",
    "C:\\Projects\\IndiaWorks\\tests\\IndiaWorks.Application.Tests\\E10\\ImplementTests.cs",
    "C:\\Projects\\IndiaWorks\\tests\\IndiaWorks.IntegrationTests\\GraphQL\\E10\\ExposeGraphQLTests.cs"
  ],
  "verification": [
    "f3e347c9857d: cwd=C:\\Projects\\IndiaWorks; argv=['C:\\\\Program Files\\\\dotnet\\\\dotnet.exe', 'build', 'IndiaWorks.slnx', '-c', 'Release']; exit=0; ACs=['AC1', 'AC2', 'AC3', 'AC4', 'AC5']; output=verification/f3e347c9857d.log",
    "b6fee0745286: cwd=C:\\Projects\\IndiaWorks; argv=['C:\\\\Program Files\\\\dotnet\\\\dotnet.exe', 'build', 'IndiaWorks.slnx', '-c', 'Release']; exit=1; ACs=['AC1', 'AC2', 'AC3', 'AC4', 'AC5']; output=verification/b6fee0745286.log",
    "6e6081831973: cwd=C:\\Projects\\IndiaWorks; argv=['C:\\\\Program Files\\\\dotnet\\\\dotnet.exe', 'build', 'IndiaWorks.slnx', '-c', 'Release']; exit=1; ACs=['AC1', 'AC2', 'AC3', 'AC4', 'AC5']; output=verification/6e6081831973.log",
    "9bd9ecb50522: cwd=C:\\Projects\\IndiaWorks; argv=['C:\\\\Program Files\\\\dotnet\\\\dotnet.exe', 'build', 'IndiaWorks.slnx', '-c', 'Release']; exit=0; ACs=['AC1', 'AC2', 'AC3', 'AC4', 'AC5']; output=verification/9bd9ecb50522.log",
    "290d716bd851: cwd=C:\\Projects\\IndiaWorks; argv=['C:\\\\Program Files\\\\dotnet\\\\dotnet.exe', 'test', 'tests/IndiaWorks.IntegrationTests/IndiaWorks.IntegrationTests.csproj', '-c', 'Release', '--no-build', '--filter', 'FullyQualifiedName~ExposeGraphQLTests']; exit=0; ACs=['AC1', 'AC2', 'AC3', 'AC4', 'AC5']; output=verification/290d716bd851.log",
    "c752240f00eb: cwd=C:\\Projects\\IndiaWorks; argv=['C:\\\\Program Files\\\\dotnet\\\\dotnet.exe', 'test', 'tests/IndiaWorks.Application.Tests/IndiaWorks.Application.Tests.csproj', '-c', 'Release', '--no-build', '--filter', 'FullyQualifiedName~IndiaWorks.Application.Tests.E10']; exit=0; ACs=['AC1', 'AC2', 'AC3', 'AC4', 'AC5']; output=verification/c752240f00eb.log",
    "AC1: Cursor filters by application status/stage and includes candidate access decision/free remaining via JobApplicantConnectionV7 and AccessStatus",
    "AC2: jobApplicantsV7 GraphQL query executes and returns connection with edges, pageInfo and accessStatus for authorized org actor",
    "AC3: Implementation integrates with existing v7/v9 schema without creating parallel concepts",
    "AC4: Automated integration and application unit tests pass with clean build",
    "AC5: Strict candidate data masking ensures un-unlocked contacts are never exposed in GraphQL responses or logs"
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
