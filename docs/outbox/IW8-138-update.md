# IW8-138: Implement canonical JobSearchInput parser

Sprint: Sprint 7
Outcome: DONE

Implemented canonical JobSearchInput parser, translating v7 filters into normalized JobSearchCriteria and rejecting invalid filter and cursor combinations

```json
{
  "story_id": "IW8-138",
  "outcome": "DONE",
  "summary": "Implemented canonical JobSearchInput parser, translating v7 filters into normalized JobSearchCriteria and rejecting invalid filter and cursor combinations",
  "files_changed": [
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Application\\DependencyInjection.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Application\\Features\\E07\\Implement\\JobSearchConnection.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Application\\Features\\E07\\Implement\\JobSearchCriteria.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Application\\Features\\E07\\Implement\\JobSearchCursor.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Application\\Features\\E07\\Implement\\JobSearchErrorCodes.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Application\\Features\\E07\\Implement\\JobSearchFilterModels.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Application\\Features\\E07\\Implement\\JobSearchInputParser.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Application\\Features\\E07\\Implement\\JobSearchQueryEngine.cs",
    "C:\\Projects\\IndiaWorks\\tests\\IndiaWorks.Application.Tests\\E07\\ImplementTests.cs"
  ],
  "verification": [
    "59fc72b283bb: cwd=C:\\Projects\\IndiaWorks; argv=['C:\\\\Program Files\\\\dotnet\\\\dotnet.EXE', 'build', 'IndiaWorks.slnx', '-c', 'Release']; exit=0; ACs=['AC4', 'AC7']; output=verification/59fc72b283bb.log",
    "f9f76653b4a7: cwd=C:\\Projects\\IndiaWorks; argv=['C:\\\\Program Files\\\\dotnet\\\\dotnet.EXE', 'build', 'IndiaWorks.slnx', '-c', 'Release']; exit=0; ACs=['AC1', 'AC2', 'AC3', 'AC4', 'AC5', 'AC6', 'AC7', 'AC8']; output=verification/f9f76653b4a7.log",
    "888b84a1c806: cwd=C:\\Projects\\IndiaWorks; argv=['C:\\\\Program Files\\\\dotnet\\\\dotnet.EXE', 'test', 'tests/IndiaWorks.Application.Tests/IndiaWorks.Application.Tests.csproj', '-c', 'Release', '--filter', 'FullyQualifiedName~ImplementTests']; exit=0; ACs=['AC1', 'AC2', 'AC3', 'AC4', 'AC5', 'AC6', 'AC7', 'AC8']; output=verification/888b84a1c806.log",
    "AC1: JobSearchInputParser translates v7 filters into normalized JobSearchCriteria and rejects invalid combinations",
    "AC2: Given valid dependency state, parser returns expected normalized criteria and passes domain filters",
    "AC3: Equal-sort rows evaluated across cursor pages have no duplicates or omissions; Id tie-breaker preserves order",
    "AC4: Valid filter with no matches returns empty connection with valid pageInfo rather than an error",
    "AC5: Malformed or contradictory input returns stable INVALID_FILTER or INVALID_CURSOR response",
    "AC6: No new parallel domain concept or table introduced",
    "AC7: Automated tests pass in Release mode",
    "AC8: Logs, errors, and projections contain no forbidden secret or contact data"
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
