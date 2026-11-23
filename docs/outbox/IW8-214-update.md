# IW8-214: Implement full candidate projection rebuild command

Sprint: Sprint 11
Outcome: DONE

Implemented candidate projection rebuild command and worker with deterministic truncation, watermark filtering, and strict exclusion of contact PII.

```json
{
  "story_id": "IW8-214",
  "outcome": "DONE",
  "summary": "Implemented candidate projection rebuild command and worker with deterministic truncation, watermark filtering, and strict exclusion of contact PII.",
  "files_changed": [],
  "verification": [
    "803b04997c24: cwd=C:\\Projects\\IndiaWorks; argv=['C:\\\\Program Files\\\\dotnet\\\\dotnet.EXE', 'test', 'tests\\\\IndiaWorks.IntegrationTests\\\\IndiaWorks.IntegrationTests.csproj', '-c', 'Release', '--no-build', '--filter', 'FullyQualifiedName~ImplementWorkerTests']; exit=0; ACs=['AC1', 'AC2', 'AC3', 'AC4', 'AC5']; output=verification/803b04997c24.log",
    "c0c7abf52238: cwd=C:\\Projects\\IndiaWorks; argv=['C:\\\\Program Files\\\\dotnet\\\\dotnet.EXE', 'build', 'IndiaWorks.slnx', '-c', 'Release']; exit=0; ACs=['AC2', 'AC4']; output=verification/c0c7abf52238.log",
    "AC1: Implemented RebuildCandidateSearchProjectionsHandler and EfCandidateSearchProjectionWriteRepository with deterministic truncate and watermark filtering; CandidateSearchProjection excludes all contact PII.",
    "AC2: Follows established E07/E11 worker and repository pattern reusing CandidateProfile aggregates and CandidateSearchProjection without parallel source of truth.",
    "AC3: Validation failure on negative batch size returns stable machine-readable error code VALIDATION_FAILED.",
    "AC4: ImplementWorkerTests covers 4 unit/integration tests including truncate, rebuild, watermark filtering, and negative batch size validation.",
    "AC5: Worker and handler log only record counts, watermark, and elapsed time; zero sensitive tokens or contact values logged."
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
