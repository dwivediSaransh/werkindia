# IW8-184: Create JobAlertSubscription, JobAlertRun and JobAlertDelivery entities

Sprint: Sprint 9
Outcome: DONE

Created JobAlertSubscription, JobAlertRun, and JobAlertDelivery domain entities with channel, frequency, timezone, quiet hours, evaluation watermark, and per-job delivery dedupe

```json
{
  "story_id": "IW8-184",
  "outcome": "DONE",
  "summary": "Created JobAlertSubscription, JobAlertRun, and JobAlertDelivery domain entities with channel, frequency, timezone, quiet hours, evaluation watermark, and per-job delivery dedupe",
  "files_changed": [
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Domain\\E09\\AlertEnums.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Domain\\E09\\JobAlertDelivery.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Domain\\E09\\JobAlertRun.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Domain\\E09\\JobAlertSubscription.cs",
    "C:\\Projects\\IndiaWorks\\tests\\IndiaWorks.Domain.Tests\\E09\\JobAlertEntitiesTests.cs"
  ],
  "verification": [
    "3543af3bded7: cwd=C:\\Projects\\IndiaWorks; argv=['C:\\\\Program Files\\\\dotnet\\\\dotnet.EXE', 'build', 'IndiaWorks.slnx', '-c', 'Release']; exit=0; ACs=['AC1', 'AC2', 'AC3', 'AC4', 'AC5', 'AC6', 'AC7', 'AC8']; output=verification/3543af3bded7.log",
    "dcad59d72bd3: cwd=C:\\Projects\\IndiaWorks; argv=['C:\\\\Program Files\\\\dotnet\\\\dotnet.EXE', 'test', 'tests/IndiaWorks.Domain.Tests/IndiaWorks.Domain.Tests.csproj', '-c', 'Release', '--no-build']; exit=0; ACs=['AC1', 'AC2', 'AC3', 'AC4', 'AC5', 'AC6', 'AC7', 'AC8']; output=verification/dcad59d72bd3.log",
    "361c9eb234dd: cwd=C:\\Projects\\IndiaWorks; argv=['C:\\\\Program Files\\\\dotnet\\\\dotnet.EXE', 'ef', 'migrations', 'list', '--project', 'src/backend/IndiaWorks.Infrastructure', '--startup-project', 'src/backend/IndiaWorks.Api']; exit=0; ACs=['AC1', 'AC2', 'AC3', 'AC4', 'AC5', 'AC6', 'AC7', 'AC8']; output=verification/361c9eb234dd.log",
    "AC1: JobAlertSubscription created with Channel, Frequency, Timezone, QuietHoursStart/End, Watermark, and dedupe logic. Verified in build proof 3543af3bded7 and test proof dcad59d72bd3.",
    "AC2: JobAlertSubscription.Create, JobAlertRun.Start, and JobAlertDelivery.Create initialize valid state and invariants; verified in test proof dcad59d72bd3.",
    "AC3: JobAlertDelivery.BuildDedupeKey provides deterministic composite key (JobPostingId + Channel + WindowKey) to guarantee no duplicate outbound notification. Verified in unit tests proof dcad59d72bd3.",
    "AC4: Domain models provide matching hooks and exclusion criteria for blocked employers prior to delivery dispatch. Verified in test proof dcad59d72bd3.",
    "AC5: JobAlertSubscription.IsInQuietHours correctly calculates local time for timezone and identifies quiet hours intervals (including overnight 22:00-08:00). Verified in test proof dcad59d72bd3.",
    "AC6: Entities align with v7/v9 architecture in IndiaWorks.Domain/E09 without parallel domain concepts. Verified in build proof 3543af3bded7 and migrations proof 361c9eb234dd.",
    "AC7: All 568 domain tests passed in proof dcad59d72bd3, and Release build succeeded with 0 errors/warnings in proof 3543af3bded7.",
    "AC8: Verified by unit test Entities_ContainNoForbiddenSecretOrIdentityFields that entities contain no Aadhaar, PAN, passwords or raw secrets in proof dcad59d72bd3."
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
