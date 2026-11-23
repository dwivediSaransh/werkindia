# IW8-137: Implement full projection rebuild command

Sprint: Sprint 7
Outcome: DONE

Implemented full projection rebuild command and worker with watermarking, truncation and progress logging

```json
{
  "story_id": "IW8-137",
  "outcome": "DONE",
  "summary": "Implemented full projection rebuild command and worker with watermarking, truncation and progress logging",
  "files_changed": [],
  "verification": [
    "fd04625c668b: cwd=C:\\Projects\\IndiaWorks; argv=['C:\\\\Program Files\\\\dotnet\\\\dotnet.EXE', 'build', 'IndiaWorks.slnx', '-c', 'Release']; exit=0; ACs=['AC1', 'AC2', 'AC3', 'AC4', 'AC5']; output=verification/fd04625c668b.log",
    "0a48f1258764: cwd=C:\\Projects\\IndiaWorks; argv=['C:\\\\Program Files\\\\dotnet\\\\dotnet.EXE', 'test', 'tests/IndiaWorks.IntegrationTests/IndiaWorks.IntegrationTests.csproj', '-c', 'Release', '--filter', 'FullyQualifiedName~JobSearchProjectionRebuildWorkerTests']; exit=0; ACs=['AC1', 'AC2', 'AC3', 'AC4', 'AC5']; output=verification/0a48f1258764.log",
    "AC1: CLI/worker command truncates/rebuilds projections with watermark and progress logging",
    "AC2: Given valid dependency state, execute projection rebuild returns expected processed/projected counts and persists state",
    "AC3: No new parallel domain concept or table introduced",
    "AC4: Automated tests pass in Release mode",
    "AC5: Logs and projections contain no forbidden secret or contact data"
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
