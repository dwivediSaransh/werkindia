# IW8-265: Create load test scripts for job search and candidate search

Sprint: Sprint 14
Outcome: DONE

Created automated concurrent load test suite and PowerShell benchmark script for GraphQL job search and candidate search endpoints, validating latency SLA, cursor stability, empty connections, and privacy bounds.

```json
{
  "story_id": "IW8-265",
  "outcome": "DONE",
  "summary": "Created automated concurrent load test suite and PowerShell benchmark script for GraphQL job search and candidate search endpoints, validating latency SLA, cursor stability, empty connections, and privacy bounds.",
  "files_changed": [
    "C:\\Projects\\IndiaWorks\\load-tests\\search-load-test.ps1",
    "C:\\Projects\\IndiaWorks\\tests\\IndiaWorks.IntegrationTests\\Load\\JobSearchCandidateSearchLoadTests.cs"
  ],
  "verification": [
    "a47e2d4c8882: cwd=C:\\Projects\\IndiaWorks; argv=['C:\\\\Program Files\\\\dotnet\\\\dotnet.EXE', 'test', 'tests/IndiaWorks.IntegrationTests/IndiaWorks.IntegrationTests.csproj', '-c', 'Release', '--filter', 'FullyQualifiedName~JobSearchCandidateSearchLoadTests']; exit=0; ACs=['AC1', 'AC2', 'AC3', 'AC4', 'AC5', 'AC6', 'AC7', 'AC8']; output=verification/a47e2d4c8882.log",
    "c64374b04ade: cwd=C:\\Projects\\IndiaWorks; argv=['C:\\\\Program Files\\\\dotnet\\\\dotnet.EXE', 'build', 'IndiaWorks.slnx', '-c', 'Release']; exit=0; ACs=['AC1', 'AC2', 'AC3', 'AC4', 'AC5', 'AC6', 'AC7', 'AC8']; output=verification/c64374b04ade.log",
    "AC1: Implemented concurrent load tests against GraphQL jobSearch and candidateSearch connections; verified concurrent execution under load.",
    "AC2: Executed load test suite against seeded dataset returning expected connection payloads and sub-second average latencies.",
    "AC3: Seeded equal-sort projections and tested cursor pagination; verified page 1 and page 2 contain zero duplicate IDs.",
    "AC4: Filtered with non-matching query and confirmed valid empty connection with totalCount 0 and hasNextPage false.",
    "AC5: Supplied malformed input (negative first count) and verified stable GraphQL validation error.",
    "AC6: No new parallel domain tables or concepts added; reuses existing projection contracts.",
    "AC7: Automated load test suite passed (5 passed in JobSearchCandidateSearchLoadTests) and Release build succeeded with 0 errors.",
    "AC8: Projections and query payloads strictly exclude raw contact details, PII, passwords, Aadhaar, and PAN; unit test confirms no sensitive fields."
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
