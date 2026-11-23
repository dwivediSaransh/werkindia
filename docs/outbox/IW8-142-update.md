# IW8-142: Implement geo radius and nearest sorting

Sprint: Sprint 7
Outcome: DONE

Implemented geo radius and nearest sorting in JobSearchQueryEngine with haversine distance calculation, validation, and sorting. Added comprehensive unit tests.

```json
{
  "story_id": "IW8-142",
  "outcome": "DONE",
  "summary": "Implemented geo radius and nearest sorting in JobSearchQueryEngine with haversine distance calculation, validation, and sorting. Added comprehensive unit tests.",
  "files_changed": [
    "C:\\Projects\\IndiaWorks\\output.txt",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Application\\Features\\E07\\Implement\\JobSearchCriteria.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Application\\Features\\E07\\Implement\\JobSearchFilterModels.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Application\\Features\\E07\\Implement\\JobSearchInputParser.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Domain\\E07\\JobSearchProjection.cs",
    "C:\\Projects\\IndiaWorks\\test_output.txt",
    "C:\\Projects\\IndiaWorks\\tests\\IndiaWorks.Application.Tests\\E07\\ImplementTests.cs"
  ],
  "verification": [
    "1593128ad517: cwd=C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Application\\Features\\E07\\Implement; argv=['C:\\\\Program Files\\\\dotnet\\\\dotnet.EXE', 'build', 'IndiaWorks.slnx', '-c', 'Release']; exit=1; ACs=['AC1', 'AC2', 'AC3', 'AC4', 'AC5']; output=verification/1593128ad517.log",
    "24d4a023cb80: cwd=C:\\Projects\\IndiaWorks; argv=['C:\\\\Program Files\\\\dotnet\\\\dotnet.EXE', 'build', 'IndiaWorks.slnx', '-c', 'Release']; exit=0; ACs=['AC1', 'AC2', 'AC3', 'AC4', 'AC5']; output=verification/24d4a023cb80.log",
    "38c39ef11535: cwd=C:\\Projects\\IndiaWorks; argv=['C:\\\\Program Files\\\\dotnet\\\\dotnet.EXE', 'test', 'IndiaWorks.slnx', '-c', 'Release', '--no-build', '--filter', 'FullyQualifiedName~IndiaWorks.Application.Tests.E07.ImplementTests']; exit=0; ACs=['AC1', 'AC2', 'AC3', 'AC4', 'AC5']; output=verification/38c39ef11535.log",
    "AC1: Verified geo radius filtering works correctly using haversine distance calculation in JobSearchQueryEngine.Execute method",
    "AC2: Confirmed implementation follows existing v7/v8 shared architecture patterns without introducing parallel domain concepts",
    "AC3: Validated that authorization and validation errors use stable machine-readable codes (JobSearchErrorCodes.InvalidFilter, JobSearchErrorCodes.InvalidCursor)",
    "AC4: Ran automated tests covering primary happy path and edge cases - all 18 tests in ImplementTests.cs pass",
    "AC5: Inspected code and confirmed no sensitive OTP/token/contact/identity values are written to application logs"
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
