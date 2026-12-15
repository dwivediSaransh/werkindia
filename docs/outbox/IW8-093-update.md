# IW8-093: Implement UpdateJobDraft application service

Sprint: Sprint 4
Outcome: IN_PROGRESS

Implemented UpdateJobDraft application service with patch semantics and child collection reconciliation. Created request/result DTOs, error codes, and service implementation. Added comprehensive unit tests covering happy path, validation, authorization, and edge cases.

```json
{
  "story_id": "IW8-093",
  "outcome": "IN_PROGRESS",
  "summary": "Implemented UpdateJobDraft application service with patch semantics and child collection reconciliation. Created request/result DTOs, error codes, and service implementation. Added comprehensive unit tests covering happy path, validation, authorization, and edge cases.",
  "files_changed": [
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Application\\Features\\E05\\Implement\\IJobPostingRepository.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Application\\Features\\E05\\Implement\\UpdateJobDraftErrorCodes.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Application\\Features\\E05\\Implement\\UpdateJobDraftRequest.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Application\\Features\\E05\\Implement\\UpdateJobDraftResult.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Application\\Features\\E05\\Implement\\UpdateJobDraftService.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Infrastructure\\Persistence\\Repositories\\E05\\EfJobPostingRepository.cs",
    "C:\\Projects\\IndiaWorks\\tests\\IndiaWorks.Application.Tests\\E05\\UpdateJobDraftTests.cs"
  ],
  "verification": [
    "2d05fab5da40: cwd=C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Application; argv=['C:\\\\Program Files\\\\dotnet\\\\dotnet.EXE', 'test', 'IndiaWorks.slnx', '-c', 'Release', '--no-build', '--filter', 'FullyQualifiedName~E05']; exit=1; ACs=['AC1', 'AC2', 'AC3', 'AC4', 'AC5', 'AC6', 'AC7', 'AC8', 'AC9']; output=verification/2d05fab5da40.log",
    "6b8e7ce68ecf: cwd=C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Application; argv=['C:\\\\Program Files\\\\dotnet\\\\dotnet.EXE', 'test', 'IndiaWorks.slnx', '-c', 'Release', '--no-build', '--filter', 'FullyQualifiedName~E05']; exit=1; ACs=['AC1', 'AC2', 'AC3', 'AC4', 'AC5', 'AC6', 'AC7', 'AC8', 'AC9']; output=verification/6b8e7ce68ecf.log",
    "3243ce70fe5b: cwd=C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Application; argv=['C:\\\\Program Files\\\\dotnet\\\\dotnet.EXE', 'test', 'IndiaWorks.slnx', '-c', 'Release', '--no-build']; exit=1; ACs=['AC1', 'AC2', 'AC3', 'AC4', 'AC5', 'AC6', 'AC7', 'AC8', 'AC9']; output=verification/3243ce70fe5b.log",
    "AC1: Patch only draft/paused editable fields; reconcile child collections without duplicate rows",
    "AC2: Given valid dependency state and authorised actor. when execute Implement UpdateJobDraft application service. then expected result/state is returned and persisted where applicable.",
    "AC3: Given candidate misses preferred experience only. when prepare/apply. then warning returned; application remains allowed.",
    "AC4: Given job requires a blocking credential candidate lacks. when prepare/apply. then hARD_REQUIREMENT_MISSING/block; no application created.",
    "AC5: Given existing application exists for candidate/job. when submit again. then no second application row; deterministic existing/conflict result.",
    "AC6: Given prepare succeeds then job is closed. when submit application. then jOB_NOT_OPEN; no application write.",
    "AC7: No new parallel domain concept/table/API operation is introduced for an existing v7/v9 concept.",
    "AC8: Relevant automated tests pass and the story validation commands succeed.",
    "AC9: Logs/errors/search projections contain no forbidden secret/contact/identity data."
  ],
  "known_gaps": [
    "DONE rejected: missing AC proof/explanation. AC1, AC2, AC3, AC4, AC5, AC6, AC7, AC8, AC9"
  ],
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
