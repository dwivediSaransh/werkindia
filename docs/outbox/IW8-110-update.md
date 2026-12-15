# IW8-110: Implement publish/pause/resume/close job services

Sprint: Sprint 5
Outcome: DONE

Implemented JobLifecycleService with PublishAsync, PauseAsync, ResumeAsync, CloseAsync orchestrating publish/pause/resume/close job lifecycle actions. Publish checks job validation (IW8-094), active-job entitlement (IW8-064), and moderation decision policy (IW8-108). All actions authorize via active membership + CanManageJobs. 11 new tests added, all 286 Application.Tests pass, build succeeds.

```json
{
  "story_id": "IW8-110",
  "outcome": "DONE",
  "summary": "Implemented JobLifecycleService with PublishAsync, PauseAsync, ResumeAsync, CloseAsync orchestrating publish/pause/resume/close job lifecycle actions. Publish checks job validation (IW8-094), active-job entitlement (IW8-064), and moderation decision policy (IW8-108). All actions authorize via active membership + CanManageJobs. 11 new tests added, all 286 Application.Tests pass, build succeeds.",
  "files_changed": [
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Application\\DependencyInjection.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Application\\Features\\E05\\Implement\\JobLifecycleErrorCodes.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Application\\Features\\E05\\Implement\\JobLifecycleRequest.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Application\\Features\\E05\\Implement\\JobLifecycleResult.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Application\\Features\\E05\\Implement\\JobLifecycleService.cs",
    "C:\\Projects\\IndiaWorks\\tests\\IndiaWorks.Application.Tests\\E05\\ImplementTests.cs"
  ],
  "verification": [
    "db2a0c303776: cwd=C:\\Projects\\IndiaWorks; argv=['C:\\\\Program Files\\\\dotnet\\\\dotnet.EXE', 'build', 'IndiaWorks.slnx', '-c', 'Release']; exit=0; ACs=['AC1', 'AC2', 'AC3', 'AC4', 'AC5']; output=verification/db2a0c303776.log",
    "1c7649897bab: cwd=C:\\Projects\\IndiaWorks; argv=['C:\\\\Program Files\\\\dotnet\\\\dotnet.EXE', 'test', 'IndiaWorks.slnx', '-c', 'Release', '--no-build', '--filter', 'FullyQualifiedName~Application.Tests']; exit=0; ACs=['AC1', 'AC2', 'AC3', 'AC4', 'AC5']; output=verification/1c7649897bab.log",
    "AC1: PublishAsync validates via ValidateJobPublicationService (IW8-094), checks entitlement via EntitlementEvaluator with JOB_SLOTS code (IW8-064), and checks moderation review status must be Approved (IW8-108). Tests: PublishAsync_HappyPath, PublishAsync_NoActiveSubscription_ReturnsEntitlementDenied, PublishAsync_ModerationNotApproved_ReturnsModerationNotApproved.",
    "AC2: PublishAsync_HappyPath_ReturnsSuccessAndPersistsState verifies job transitions to Published, PostedAt is set, and event recorded. PauseAsync/ResumeAsync/CloseAsync happy path tests verify success and event recording. CloseAsync_HappyPath verifies status changes to Closed. All 11 tests pass.",
    "AC3: No new domain concept, table, or API operation introduced. Reuses existing JobPosting aggregate (Publish/Pause/Resume/Close methods), DraftStatus enum, JobPublicationEvent entity, and IJobPublicationEventRepository from IW8-080/IW8-109. No schema change.",
    "AC4: dotnet build IndiaWorks.slnx -c Release succeeds (0 warnings, 0 errors). dotnet test IndiaWorks.slnx -c Release --no-build --filter FullyQualifiedName~Application.Tests passes: 286 passed, 0 failed.",
    "AC5: PublishAsync_ValidationDoesNotExposeSensitiveValues test verifies error messages do not contain @, token, password, aadhaar, pan, email, or phone. All error messages are static strings with no dynamic sensitive data."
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
