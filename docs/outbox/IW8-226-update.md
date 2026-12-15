# IW8-226: Add candidate search/unlock/reveal integration tests

Sprint: Sprint 11
Outcome: DONE

Added comprehensive candidate search, unlock, and reveal integration tests covering discoverability, blocking, five-free gate, quota deduplication across jobs, stable pagination, and privacy

```json
{
  "story_id": "IW8-226",
  "outcome": "DONE",
  "summary": "Added comprehensive candidate search, unlock, and reveal integration tests covering discoverability, blocking, five-free gate, quota deduplication across jobs, stable pagination, and privacy",
  "files_changed": [
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Application\\DependencyInjection.cs",
    "C:\\Projects\\IndiaWorks\\tests\\IndiaWorks.IntegrationTests\\GraphQL\\E11\\CandidateSearchUnlockRevealIntegrationTests.cs"
  ],
  "verification": [
    "ba7f5a855eff: cwd=C:\\Projects\\IndiaWorks; argv=['C:\\\\Program Files\\\\dotnet\\\\dotnet.EXE', 'test', 'tests/IndiaWorks.IntegrationTests/IndiaWorks.IntegrationTests.csproj', '-c', 'Release', '--filter', 'FullyQualifiedName~CandidateSearchUnlockRevealIntegrationTests']; exit=0; ACs=['AC1', 'AC2', 'AC3', 'AC4', 'AC5', 'AC6', 'AC7', 'AC8', 'AC9']; output=verification/ba7f5a855eff.log",
    "AC1: Discoverability, blocking, five-free, paid search/reveal quotas and same-candidate dedupe across jobs verified.",
    "AC2: Happy path verified with authorized actor executing search, unlock, and contact reveal.",
    "AC3: First free candidate transitions quota cleanly to freeUsed=1 and freeRemaining=4.",
    "AC4: Fifth free candidate enforces quota exhaustion with freeUsed=5 and freeRemaining=0.",
    "AC5: Sixth candidate triggers paywall requirement without leaking candidate details.",
    "AC6: Idempotent access on already unlocked candidate returns existing access without quota decrement.",
    "AC7: Reuses existing domain models, GraphQL operations, and error codes without introducing parallel concepts.",
    "AC8: All candidate search, unlock, and reveal integration tests pass cleanly under Release configuration.",
    "AC9: Projections and logs strictly avoid leaking forbidden contact, identity, or secret data."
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
