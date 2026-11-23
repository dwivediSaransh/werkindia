# IW8-236: Create in-app notification query and read state

Sprint: Sprint 12
Outcome: DONE

Exposed in-app notification queries and mark-read mutation with candidate/employer segregation

```json
{
  "story_id": "IW8-236",
  "outcome": "DONE",
  "summary": "Exposed in-app notification queries and mark-read mutation with candidate/employer segregation",
  "files_changed": [],
  "verification": [
    "e93a0d07d608: cwd=C:\\Projects\\IndiaWorks; argv=['C:\\\\Program Files\\\\dotnet\\\\dotnet.EXE', 'test', 'tests\\\\IndiaWorks.IntegrationTests\\\\IndiaWorks.IntegrationTests.csproj', '-c', 'Release', '--filter', 'FullyQualifiedName~GraphQL.E09']; exit=0; ACs=['AC1', 'AC2', 'AC3', 'AC4', 'AC5']; output=verification/e93a0d07d608.log",
    "e66d5a3a1c48: cwd=C:\\Projects\\IndiaWorks; argv=['C:\\\\Program Files\\\\dotnet\\\\dotnet.EXE', 'test', 'tests\\\\IndiaWorks.Application.Tests\\\\IndiaWorks.Application.Tests.csproj', '-c', 'Release', '--filter', 'FullyQualifiedName~E09']; exit=0; ACs=['AC1', 'AC2', 'AC3', 'AC4', 'AC5']; output=verification/e66d5a3a1c48.log",
    "554f5b1e6dd3: cwd=C:\\Projects\\IndiaWorks; argv=['C:\\\\Program Files\\\\dotnet\\\\dotnet.EXE', 'build', 'IndiaWorks.slnx', '-c', 'Release']; exit=0; ACs=['AC1', 'AC2', 'AC3', 'AC4', 'AC5']; output=verification/554f5b1e6dd3.log",
    "AC1: Expose candidate/employer notifications separately from provider delivery payloads.",
    "AC2: Notification query and read state mutation execute and return deterministic results.",
    "AC3: No new parallel domain concept or table introduced.",
    "AC4: Automated integration tests and build pass cleanly.",
    "AC5: No forbidden secret or PII logged."
  ],
  "known_gaps": [],
  "blocker": null,
  "notes": [
    "Host-generated inventory, proof records and outbox handoff.",
    "No source files changed in this run because the selected story implementation already existed; DONE is based on fresh acceptance-criteria verification."
  ],
  "obsidian_status": "OUTBOX",
  "graphify_status": "OUTBOX",
  "no_source_changes_required": true
}
```

No MCP sync claimed. Contract/rollout details, if applicable, must be recorded in the summary or AC explanations.
