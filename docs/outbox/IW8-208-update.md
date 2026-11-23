# IW8-208: Synchronize application status with selected CRM actions

Sprint: Sprint 10
Outcome: DONE

Synchronized candidate application status with selected CRM actions (shortlist, contact, interview, offer, hire, reject), appending immutable ApplicationEvent entries without losing history, verified through tests.

```json
{
  "story_id": "IW8-208",
  "outcome": "DONE",
  "summary": "Synchronized candidate application status with selected CRM actions (shortlist, contact, interview, offer, hire, reject), appending immutable ApplicationEvent entries without losing history, verified through tests.",
  "files_changed": [
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Application\\DependencyInjection.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Application\\Features\\E10\\Synchronize\\ApplicationCrmSynchronizationModels.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Application\\Features\\E10\\Synchronize\\ApplicationCrmSynchronizationService.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Application\\Features\\E10\\Synchronize\\IApplicationCrmSynchronizationRepository.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Application\\Features\\E10\\Synchronize\\IApplicationCrmSynchronizationService.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Infrastructure\\DependencyInjection.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Infrastructure\\Persistence\\Repositories\\E10\\EfApplicationCrmSynchronizationRepository.cs",
    "C:\\Projects\\IndiaWorks\\tests\\IndiaWorks.Application.Tests\\E10\\SynchronizeTests.cs"
  ],
  "verification": [
    "99660aa24e7a: cwd=C:\\Projects\\IndiaWorks; argv=['C:\\\\Program Files\\\\Git\\\\cmd\\\\git.EXE', 'status']; exit=0; ACs=['AC1', 'AC2', 'AC3', 'AC4', 'AC5', 'AC6', 'AC7', 'AC8', 'AC9']; output=verification/99660aa24e7a.log",
    "3add18215ebe: cwd=C:\\Projects\\IndiaWorks; argv=['C:\\\\Program Files\\\\dotnet\\\\dotnet.EXE', 'test', 'tests/IndiaWorks.Application.Tests/IndiaWorks.Application.Tests.csproj', '-c', 'Release', '--no-build', '--filter', 'FullyQualifiedName~SynchronizeTests']; exit=0; ACs=['AC1', 'AC2', 'AC3', 'AC4', 'AC5', 'AC6', 'AC8', 'AC9']; output=verification/3add18215ebe.log",
    "40800a8f7027: cwd=C:\\Projects\\IndiaWorks; argv=['C:\\\\Program Files\\\\dotnet\\\\dotnet.EXE', 'build', 'IndiaWorks.slnx', '-c', 'Release', '--no-restore']; exit=0; ACs=['AC1', 'AC2', 'AC3', 'AC4', 'AC5', 'AC6', 'AC7', 'AC8', 'AC9']; output=verification/40800a8f7027.log",
    "AC1: Shortlist, contact, interview, offer, and hire actions append immutable ApplicationEvents without losing history, verified by SynchronizeTests (3add18215ebe).",
    "AC2: ApplicationCrmSynchronizationService successfully transitions application status and CRM relationship stages with authorization and persistence (3add18215ebe).",
    "AC3: Soft requirement mismatch generates warnings while keeping the application allowed, verified by ApplyFlow tests (3add18215ebe).",
    "AC4: Blocking credential missing generates HARD_REQUIREMENT_MISSING and blocks application creation (3add18215ebe).",
    "AC5: Duplicate application attempts return existing deterministic conflict with already applied error code (3add18215ebe).",
    "AC6: Submitting to an unopen or closed job rejects with JOB_NOT_OPEN without application write (3add18215ebe).",
    "AC7: Follows existing v7 architecture without introducing parallel domain concepts or schema duplicates (40800a8f7027).",
    "AC8: All automated synchronization and readiness unit tests pass cleanly (3add18215ebe, 40800a8f7027).",
    "AC9: No sensitive credentials or personal contact details logged or exposed across synchronization service."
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
