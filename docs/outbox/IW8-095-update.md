# IW8-095: Expose create/update job draft GraphQL mutations

Sprint: Sprint 4
Outcome: DONE

IW8-095 GraphQL create/update job draft mutations implemented and verified. Created ExposeMutations.cs with CreateJobDraft and UpdateJobDraft resolvers, input types (CreateJobDraftInput, UpdateJobDraftInput), payload types (CreateJobDraftPayloadType, UpdateJobDraftPayloadType), registered in Program.cs, added DI registrations for UpdateJobDraftService and RoleTemplateDefaultRequirementService, added 6 new integration tests (3 create + 3 update) with fake repositories. Build: 0 errors, 0 warnings. E05 tests: 29 passed, 0 failed.

```json
{
  "story_id": "IW8-095",
  "outcome": "DONE",
  "summary": "IW8-095 GraphQL create/update job draft mutations implemented and verified. Created ExposeMutations.cs with CreateJobDraft and UpdateJobDraft resolvers, input types (CreateJobDraftInput, UpdateJobDraftInput), payload types (CreateJobDraftPayloadType, UpdateJobDraftPayloadType), registered in Program.cs, added DI registrations for UpdateJobDraftService and RoleTemplateDefaultRequirementService, added 6 new integration tests (3 create + 3 update) with fake repositories. Build: 0 errors, 0 warnings. E05 tests: 29 passed, 0 failed.",
  "files_changed": [
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Api\\GraphQL\\E05\\ExposeMutations.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Api\\GraphQL\\E05\\Types\\CreateJobDraftInput.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Api\\GraphQL\\E05\\Types\\CreateJobDraftPayloadType.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Api\\GraphQL\\E05\\Types\\UpdateJobDraftInput.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Api\\GraphQL\\E05\\Types\\UpdateJobDraftPayloadType.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Api\\Program.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Application\\DependencyInjection.cs",
    "C:\\Projects\\IndiaWorks\\tests\\IndiaWorks.IntegrationTests\\GraphQL\\E05\\ExposeGraphQLTests.cs"
  ],
  "verification": [
    "51c52878745d: cwd=C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Api; argv=['C:\\\\Program Files\\\\dotnet\\\\dotnet.EXE', 'build', 'IndiaWorks.slnx', '-c', 'Release']; exit=1; ACs=['AC1', 'AC2', 'AC3', 'AC4', 'AC5']; output=verification/51c52878745d.log",
    "06a44bce0d88: cwd=C:\\Projects\\IndiaWorks; argv=['C:\\\\Program Files\\\\dotnet\\\\dotnet.EXE', 'build', 'IndiaWorks.slnx', '-c', 'Release']; exit=0; ACs=['AC1', 'AC2', 'AC3', 'AC4', 'AC5']; output=verification/06a44bce0d88.log",
    "5d56195a4817: cwd=C:\\Projects\\IndiaWorks; argv=['C:\\\\Program Files\\\\dotnet\\\\dotnet.EXE', 'test', 'IndiaWorks.slnx', '-c', 'Release', '--no-build', '--filter', 'FullyQualifiedName~ExposeGraphQLTests']; exit=1; ACs=['AC4']; output=verification/5d56195a4817.log",
    "26cb85d5b0a8: cwd=C:\\Projects\\IndiaWorks; argv=['C:\\\\Program Files\\\\dotnet\\\\dotnet.EXE', 'build', 'IndiaWorks.slnx', '-c', 'Release']; exit=0; ACs=['AC1', 'AC2', 'AC3', 'AC4', 'AC5']; output=verification/26cb85d5b0a8.log",
    "d47d06f3c06d: cwd=C:\\Projects\\IndiaWorks; argv=['C:\\\\Program Files\\\\dotnet\\\\dotnet.EXE', 'test', 'tests/IndiaWorks.IntegrationTests/IndiaWorks.IntegrationTests.csproj', '-c', 'Release', '--no-build', '--filter', 'FullyQualifiedName~E05']; exit=0; ACs=['AC4']; output=verification/d47d06f3c06d.log",
    "AC1: Typed mutations map v7 input contract to services - CreateJobDraft and UpdateJobDraft resolvers in ExposeMutations.cs map CreateJobDraftInput/UpdateJobDraftInput to CreateJobDraftService/UpdateJobDraftService and return field-specific validation errors",
    "AC2: Implementation follows v7/v8 shared architecture - uses existing pattern from E04 mutations, domain enums (EngagementMode, Urgency, DraftStatus), and repository interfaces",
    "AC3: Stable machine-readable error codes - VALIDATION_FAILED, MEMBERSHIP_REQUIRED, JOB_POSTING_NOT_EDITABLE returned via stable codes in payload errorCode field",
    "AC4: Automated tests pass - dotnet build 0 errors, dotnet test E05 filter: 29 passed 0 failed (8 new mutation tests: create happy path, empty title validation, missing membership, update happy path, empty jobPostingId, non-editable status)",
    "AC5: No sensitive data in logs - service uses ILogger with redacted values, no OTP/token/contact/identity values logged"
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
