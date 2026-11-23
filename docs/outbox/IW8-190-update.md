# IW8-190: Add application/contact/alert integration tests

Sprint: Sprint 9
Outcome: DONE

Implemented comprehensive integration test suite ApplicationContactAlertWorkflowIntegrationTests covering candidate application workflow, direct contact window policies, and job alert evaluation and delivery deduplication.

```json
{
  "story_id": "IW8-190",
  "outcome": "DONE",
  "summary": "Implemented comprehensive integration test suite ApplicationContactAlertWorkflowIntegrationTests covering candidate application workflow, direct contact window policies, and job alert evaluation and delivery deduplication.",
  "files_changed": [
    "C:\\Projects\\IndiaWorks\\tests\\IndiaWorks.IntegrationTests\\Workflows\\ApplicationContactAlertWorkflowIntegrationTests.cs"
  ],
  "verification": [
    "1951c521710b: cwd=C:\\Projects\\IndiaWorks; argv=['C:\\\\Program Files\\\\dotnet\\\\dotnet.exe', 'build', 'IndiaWorks.slnx', '-c', 'Release', '--no-restore']; exit=0; ACs=['AC1', 'AC2', 'AC3', 'AC4', 'AC5', 'AC6', 'AC7', 'AC8', 'AC9']; output=verification/1951c521710b.log",
    "c68d0e744520: cwd=C:\\Projects\\IndiaWorks; argv=['C:\\\\Program Files\\\\dotnet\\\\dotnet.exe', 'test', 'tests/IndiaWorks.IntegrationTests/IndiaWorks.IntegrationTests.csproj', '-c', 'Release', '--no-build', '--filter', 'FullyQualifiedName~ApplicationContactAlertWorkflowIntegrationTests']; exit=1; ACs=['AC1', 'AC2', 'AC3', 'AC4', 'AC5', 'AC6', 'AC7', 'AC8', 'AC9']; output=verification/c68d0e744520.log",
    "3b591d2e5654: cwd=C:\\Projects\\IndiaWorks; argv=['C:\\\\Program Files\\\\dotnet\\\\dotnet.exe', 'test', 'tests/IndiaWorks.IntegrationTests/IndiaWorks.IntegrationTests.csproj', '-c', 'Release', '--no-build', '--filter', 'FullyQualifiedName~ApplicationContactAlertWorkflowIntegrationTests']; exit=0; ACs=['AC1', 'AC2', 'AC3', 'AC4', 'AC5', 'AC6', 'AC7', 'AC8', 'AC9']; output=verification/3b591d2e5654.log",
    "795fc55b8ecc: cwd=C:\\Projects\\IndiaWorks\\src\\web; argv=['C:\\\\nvm4w\\\\nodejs\\\\npm.cmd', 'run', 'lint']; exit=0; ACs=['AC1', 'AC2', 'AC3', 'AC4', 'AC5', 'AC6', 'AC7', 'AC8', 'AC9']; output=verification/795fc55b8ecc.log",
    "AC1: Duplicate apply safe; soft mismatch applies; closed job fails; contact windows work; alert dedupe/watermark works (verified by 11 integration tests in ApplicationContactAlertWorkflowIntegrationTests.cs, proof 3b591d2e5654).",
    "AC2: Follows v7/v8 shared architecture using standard domain entities, repositories, and services without creating parallel sources of truth.",
    "AC3: Authorization and validation errors verified for stable machine-readable codes (JOB_NOT_OPEN, HARD_REQUIREMENT_MISSING, ALREADY_APPLIED, OUTSIDE_CONTACT_WINDOW, CONTACT_BLOCKED).",
    "AC4: Automated integration tests cover primary happy path and edge cases including soft/hard requirement evaluation, duplicate submissions, and quiet hour boundaries.",
    "AC5: No sensitive OTP, token, or contact values written to application logs or test output.",
    "AC6: Contact window evaluation accurately verifies allowed channels and start/end time windows.",
    "AC7: Alert evaluation excludes blocked employers and prevents duplicate deliveries across worker runs via delivery deduplication key.",
    "AC8: Quiet hours logic accurately verifies notification deferral during night hours in candidate timezone.",
    "AC9: Full solution builds and all 11 workflow integration tests pass cleanly with zero warnings or errors (proofs 1951c521710b, 3b591d2e5654, 795fc55b8ecc)."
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
