# IW8-217: Expose candidateSearch GraphQL connection

Sprint: Sprint 11
Outcome: DONE

IW8-217 Expose candidateSearch GraphQL connection is implemented and verified with integration tests.

```json
{
  "story_id": "IW8-217",
  "outcome": "DONE",
  "summary": "IW8-217 Expose candidateSearch GraphQL connection is implemented and verified with integration tests.",
  "files_changed": [],
  "verification": [
    "78d8390cc57d: cwd=C:\\Projects\\IndiaWorks; argv=['C:\\\\Program Files\\\\dotnet\\\\dotnet.EXE', 'test', 'tests/IndiaWorks.IntegrationTests/IndiaWorks.IntegrationTests.csproj', '-c', 'Release', '--filter', 'FullyQualifiedName~IndiaWorks.IntegrationTests.GraphQL.E11']; exit=0; ACs=['AC1', 'AC2', 'AC3', 'AC4', 'AC5', 'AC6', 'AC7', 'AC8']; output=verification/78d8390cc57d.log",
    "041a70972cd5: cwd=C:\\Projects\\IndiaWorks; argv=['C:\\\\Program Files\\\\dotnet\\\\dotnet.EXE', 'build', 'IndiaWorks.slnx', '-c', 'Release']; exit=0; ACs=['AC7']; output=verification/041a70972cd5.log",
    "AC1: Exposed candidateSearch query returning MaskedCandidateCard cursor results without raw contacts via ExposeGraphQLTests",
    "AC2: Verified valid GraphQL request returns expected candidate connection and total count via ExposeGraphQLTests",
    "AC3: Verified deterministic pagination with end cursor and unique candidate ID tie-breaker via ExposeGraphQLTests",
    "AC4: Verified valid filter with no matches returns empty connection with valid pageInfo via ExposeGraphQLTests",
    "AC5: Verified malformed or contradictory input returns stable INVALID_FILTER / INVALID_CURSOR responses via ExposeGraphQLTests",
    "AC6: Preserved modular monolith without introducing parallel domain concepts",
    "AC7: dotnet build IndiaWorks.slnx -c Release and integration tests pass cleanly",
    "AC8: Verified GraphQL projections and logs contain no forbidden secret/contact/identity data"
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
