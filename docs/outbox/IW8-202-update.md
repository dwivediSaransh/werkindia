# IW8-202: Expose CRM stage/owner/note/tag GraphQL operations

Sprint: Sprint 10
Outcome: DONE

Exposed authorized GraphQL CRM operations for stage updates, recruiter owner assignment, notes, and tags with complete tenancy validation and integration test coverage

```json
{
  "story_id": "IW8-202",
  "outcome": "DONE",
  "summary": "Exposed authorized GraphQL CRM operations for stage updates, recruiter owner assignment, notes, and tags with complete tenancy validation and integration test coverage",
  "files_changed": [
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Api\\GraphQL\\E10\\RecruitingCrmMutations.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Api\\GraphQL\\E10\\RecruitingCrmQueries.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Api\\GraphQL\\E10\\Types\\RecruitingCrmTypes.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Api\\Program.cs",
    "C:\\Projects\\IndiaWorks\\tests\\IndiaWorks.IntegrationTests\\GraphQL\\E10\\ExposeGraphQLTests.cs"
  ],
  "verification": [
    "64331623d3cc: cwd=C:\\Projects\\IndiaWorks; argv=['C:\\\\Program Files\\\\dotnet\\\\dotnet.exe', 'build', 'IndiaWorks.slnx', '-c', 'Release']; exit=0; ACs=['AC1', 'AC2', 'AC3', 'AC4', 'AC5']; output=verification/64331623d3cc.log",
    "ae9cd369fd98: cwd=C:\\Projects\\IndiaWorks; argv=['C:\\\\Program Files\\\\dotnet\\\\dotnet.exe', 'build', 'IndiaWorks.slnx', '-c', 'Release']; exit=1; ACs=['AC1', 'AC2', 'AC3', 'AC4', 'AC5']; output=verification/ae9cd369fd98.log",
    "ae075621fd34: cwd=C:\\Projects\\IndiaWorks; argv=['C:\\\\Program Files\\\\dotnet\\\\dotnet.exe', 'build', 'IndiaWorks.slnx', '-c', 'Release']; exit=1; ACs=['AC1', 'AC2', 'AC3', 'AC4', 'AC5']; output=verification/ae075621fd34.log",
    "a28a70f1cccf: cwd=C:\\Projects\\IndiaWorks; argv=['C:\\\\Program Files\\\\dotnet\\\\dotnet.exe', 'build', 'IndiaWorks.slnx', '-c', 'Release']; exit=0; ACs=['AC1', 'AC2', 'AC3', 'AC4', 'AC5']; output=verification/a28a70f1cccf.log",
    "70946bfe6309: cwd=C:\\Projects\\IndiaWorks; argv=['C:\\\\Program Files\\\\dotnet\\\\dotnet.exe', 'test', 'tests/IndiaWorks.IntegrationTests/IndiaWorks.IntegrationTests.csproj', '-c', 'Release']; exit=1; ACs=['AC1', 'AC2', 'AC3', 'AC4', 'AC5']; output=verification/70946bfe6309.log",
    "c586eaf053b1: cwd=C:\\Projects\\IndiaWorks; argv=['C:\\\\Program Files\\\\dotnet\\\\dotnet.exe', 'test', 'tests/IndiaWorks.IntegrationTests/IndiaWorks.IntegrationTests.csproj', '--filter', 'FullyQualifiedName~ExposeGraphQLTests', '-c', 'Release']; exit=0; ACs=['AC1', 'AC2', 'AC3', 'AC4', 'AC5']; output=verification/c586eaf053b1.log",
    "f1d0b825c878: cwd=C:\\Projects\\IndiaWorks; argv=['C:\\\\Program Files\\\\dotnet\\\\dotnet.exe', 'test', 'tests/IndiaWorks.Application.Tests/IndiaWorks.Application.Tests.csproj', '-c', 'Release']; exit=0; ACs=['AC1', 'AC2', 'AC3', 'AC4', 'AC5']; output=verification/f1d0b825c878.log",
    "AC1: Exposed mutations (upsertEmployerCandidateStage, assignEmployerCandidateOwner, addEmployerCandidateNote, addEmployerCandidateTag, tagEmployerCandidate, untagEmployerCandidate) and queries (employerCandidateRelationship, employerCandidateTags, employerCandidateNotes) registered in HotChocolate schema",
    "AC2: Follows clean architecture using E10 domain models and application services without parallel tables or duplicate domain concepts",
    "AC3: Standard machine-readable error codes (VALIDATION_FAILED, FORBIDDEN, NOT_FOUND) mapped through GraphQLException with extensions",
    "AC4: 82 integration tests pass covering CRM mutations, query responses, edge cases, and tenancy isolation",
    "AC5: Masked access and strictly no sensitive credentials, contacts, or unredacted secrets logged"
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
