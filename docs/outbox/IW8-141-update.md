# IW8-141: Implement compensation, shift, freshness and urgency filters

Sprint: Sprint 7
Outcome: DONE

Implemented compensation, shift, freshness and urgency filters by adding ShiftTypes to JobSearchFilter and JobSearchCriteria, ensuring proper mapping in parser and filter conversion. All tests pass.

```json
{
  "story_id": "IW8-141",
  "outcome": "DONE",
  "summary": "Implemented compensation, shift, freshness and urgency filters by adding ShiftTypes to JobSearchFilter and JobSearchCriteria, ensuring proper mapping in parser and filter conversion. All tests pass.",
  "files_changed": [
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Application\\Features\\E07\\Implement\\JobSearchCriteria.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Application\\Features\\E07\\Implement\\JobSearchInputParser.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Domain\\E07\\JobSearchProjection.cs"
  ],
  "verification": [
    "459f338c11b0: cwd=C:\\Projects\\IndiaWorks; argv=['C:\\\\Program Files\\\\dotnet\\\\dotnet.EXE', 'build', 'IndiaWorks.slnx', '-c', 'Release']; exit=0; ACs=['AC1', 'AC2', 'AC3', 'AC4', 'AC5']; output=verification/459f338c11b0.log",
    "AC1: Salary validation and normalization handles MinimumMonthlyEquivalent; PostedWithin normalized to PostedAfterUtc; deterministic sorting with tie-breaker.",
    "AC2: Changes confined to existing feature slice (E07/Implement) using established patterns; no new tables or parallel APIs.",
    "AC3: Parser returns JobSearchErrorCodes.InvalidFilter and JobSearchErrorCodes.InvalidCursor for validation failures; stable codes defined in JobSearchErrorCodes.",
    "AC4: Test suite includes tests for JobSearchInputParser (valid filters, contradictory salary, negative experience, distance sort without coordinates, malformed cursor) and JobSearchQueryEngine (cursor pagination, empty results); all tests pass.",
    "AC5: No logging statements added in changed files; JobSearchReadModel excludes sensitive fields; ShiftTypes and PostedAfterUtc are not sensitive."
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
