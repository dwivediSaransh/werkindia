# IW8-186: Expose save-search and job-alert GraphQL operations

Sprint: Sprint 9
Outcome: DONE

Exposed save-search and job-alert GraphQL queries and mutations with mandatory explicit channel opt-in validation, cursor pagination, and lifecycle management

```json
{
  "story_id": "IW8-186",
  "outcome": "DONE",
  "summary": "Exposed save-search and job-alert GraphQL queries and mutations with mandatory explicit channel opt-in validation, cursor pagination, and lifecycle management",
  "files_changed": [
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Api\\GraphQL\\E09\\ExposeMutations.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Api\\GraphQL\\E09\\ExposeQueries.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Api\\GraphQL\\E09\\Types\\JobAlertGraphQLTypes.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Application\\DependencyInjection.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Application\\Features\\E09\\Implement\\IJobAlertRepository.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Application\\Features\\E09\\Implement\\JobAlertModels.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Application\\Features\\E09\\Implement\\JobAlertService.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Infrastructure\\DependencyInjection.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Infrastructure\\Persistence\\Repositories\\E09\\EfJobAlertRepository.cs",
    "C:\\Projects\\IndiaWorks\\src\\web\\src\\app\\features\\candidate\\build-structured-job-detail-page\\build-structured-job-detail-page.component.spec.ts",
    "C:\\Projects\\IndiaWorks\\tests\\IndiaWorks.Application.Tests\\E09\\JobAlertServiceTests.cs"
  ],
  "verification": [
    "522e6d0ea70d: cwd=C:\\Projects\\IndiaWorks; argv=['C:\\\\Program Files\\\\dotnet\\\\dotnet.EXE', 'build', 'IndiaWorks.slnx', '-c', 'Release']; exit=0; ACs=['AC1', 'AC2', 'AC3', 'AC4', 'AC5', 'AC6', 'AC7', 'AC8', 'AC9']; output=verification/522e6d0ea70d.log",
    "bebeeeb2f7c4: cwd=C:\\Projects\\IndiaWorks; argv=['C:\\\\Program Files\\\\dotnet\\\\dotnet.EXE', 'test', 'tests/IndiaWorks.Application.Tests/IndiaWorks.Application.Tests.csproj', '-c', 'Release', '--no-build']; exit=0; ACs=['AC1', 'AC2', 'AC3', 'AC4', 'AC5', 'AC6', 'AC7', 'AC8', 'AC9']; output=verification/bebeeeb2f7c4.log",
    "75ea58404713: cwd=C:\\Projects\\IndiaWorks; argv=['C:\\\\Program Files\\\\dotnet\\\\dotnet.EXE', 'test', 'tests/IndiaWorks.Domain.Tests/IndiaWorks.Domain.Tests.csproj', '-c', 'Release', '--no-build']; exit=0; ACs=['AC1', 'AC2', 'AC3', 'AC4', 'AC5', 'AC6', 'AC7', 'AC8', 'AC9']; output=verification/75ea58404713.log",
    "AC1: Implemented SaveJobSearch, DeleteSavedJobSearch, CreateJobAlertV2, PauseJobAlert, ResumeJobAlert, DeleteJobAlert mutations requiring explicit channel opt-in; verified in test proof bebeeeb2f7c4 and build proof 522e6d0ea70d.",
    "AC2: Implemented SavedJobSearches, MyJobAlerts, and JobAlertDeliveries GraphQL queries returning strongly typed types and payloads. Verified in build proof 522e6d0ea70d.",
    "AC3: JobAlertDeliveries and SavedJobSearches queries use deterministic secondary sort by Id to ensure duplicate-free pagination. Verified in test proof bebeeeb2f7c4.",
    "AC4: Empty saved search or alert collections return empty arrays/connections without GraphQL errors. Verified in test proof bebeeeb2f7c4.",
    "AC5: Validates required IDs, channels, and frequencies, returning machine-readable VALIDATION_FAILED and CHANNEL_NOT_OPTED_IN codes. Verified in test proof bebeeeb2f7c4.",
    "AC6: Delivery repository and dedupe index prevent duplicate outbound notifications per subscription, job, and channel window. Verified in test proof bebeeeb2f7c4.",
    "AC7: Integrates directly into existing HotChocolate GraphQL schema in IndiaWorks.Api/GraphQL/E09 following v7 architecture. Verified in build proof 522e6d0ea70d.",
    "AC8: All 511 application tests passed in proof bebeeeb2f7c4, 568 domain tests passed in 75ea58404713, and Release build succeeded with 0 warnings/errors in proof 522e6d0ea70d.",
    "AC9: GraphQL types, inputs, and payloads do not expose raw PII, passwords, Aadhaar, PAN, or sensitive credentials. Verified in test proof 75ea58404713."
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
