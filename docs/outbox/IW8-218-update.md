# IW8-218: Implement jobCandidateMatches query

Sprint: Sprint 11
Outcome: DONE

IW8-218 JobCandidateMatches query service implemented with prefilled filters and structured match explanations.

```json
{
  "story_id": "IW8-218",
  "outcome": "DONE",
  "summary": "IW8-218 JobCandidateMatches query service implemented with prefilled filters and structured match explanations.",
  "files_changed": [
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Application\\Features\\E11\\Implement\\JobCandidateMatchesService.cs"
  ],
  "verification": [
    "b229b617398a: cwd=C:\\Projects\\IndiaWorks; argv=['C:\\\\Program Files\\\\dotnet\\\\dotnet.EXE', 'test', 'tests/IndiaWorks.Application.Tests/IndiaWorks.Application.Tests.csproj', '-c', 'Release', '--filter', 'FullyQualifiedName~IndiaWorks.Application.Tests.E11.ImplementTests']; exit=0; ACs=['AC1', 'AC2', 'AC3', 'AC4', 'AC5']; output=verification/b229b617398a.log",
    "66d28d3f9fc5: cwd=C:\\Projects\\IndiaWorks; argv=['C:\\\\Program Files\\\\dotnet\\\\dotnet.EXE', 'build', 'IndiaWorks.slnx', '-c', 'Release']; exit=0; ACs=['AC4']; output=verification/66d28d3f9fc5.log",
    "AC1: JobCandidateMatchesService evaluates job requirements to construct CandidateSearchFilter and match explanations.",
    "AC2: Authorised organisation members retrieve matched candidates with scores and explanations, returning Forbidden for unauthorised actors.",
    "AC3: Reuses existing CandidateSearchService and CandidateSearchProjection domain models without duplicate structures.",
    "AC4: All 12 focused xUnit unit tests in ImplementTests pass and Release build succeeds.",
    "AC5: Candidate match explanations and search logs contain no forbidden secret or raw PII data."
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
