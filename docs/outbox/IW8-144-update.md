# IW8-144: Implement employer trust/source/sector/industry filters

Sprint: Sprint 7
Outcome: DONE

Implemented employer trust/source/sector/industry filters by extending JobSearchFilter and JobSearchInput records, adding filtering logic in JobSearchQueryEngine, and updating parsing. All tests pass.

```json
{
  "story_id": "IW8-144",
  "outcome": "DONE",
  "summary": "Implemented employer trust/source/sector/industry filters by extending JobSearchFilter and JobSearchInput records, adding filtering logic in JobSearchQueryEngine, and updating parsing. All tests pass.",
  "files_changed": [
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Application\\Features\\E07\\Implement\\JobSearchCriteria.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Application\\Features\\E07\\Implement\\JobSearchInputParser.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Domain\\E07\\JobSearchProjection.cs",
    "C:\\Projects\\IndiaWorks\\tests\\IndiaWorks.Application.Tests\\E07\\ImplementTests.cs"
  ],
  "verification": [
    "9c4f2fd83ae7: cwd=C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Application\\Features\\E07\\Implement; argv=['C:\\\\Program Files\\\\dotnet\\\\dotnet.EXE', 'build', 'IndiaWorks.slnx', '-c', 'Release']; exit=1; ACs=['AC1', 'AC2', 'AC3', 'AC4', 'AC5']; output=verification/9c4f2fd83ae7.log",
    "7b9af1986e42: cwd=C:\\Projects\\IndiaWorks; argv=['C:\\\\Program Files\\\\dotnet\\\\dotnet.EXE', 'build', 'IndiaWorks.slnx', '-c', 'Release']; exit=1; ACs=['AC1', 'AC2', 'AC3', 'AC4', 'AC5']; output=verification/7b9af1986e42.log",
    "31d5b5556ca5: cwd=C:\\Projects\\IndiaWorks; argv=['C:\\\\Program Files\\\\dotnet\\\\dotnet.EXE', 'build', 'IndiaWorks.slnx', '-c', 'Release']; exit=1; ACs=['AC1', 'AC2', 'AC3', 'AC4', 'AC5']; output=verification/31d5b5556ca5.log",
    "00d3397317f8: cwd=C:\\Projects\\IndiaWorks; argv=['C:\\\\Program Files\\\\dotnet\\\\dotnet.EXE', 'build', 'IndiaWorks.slnx', '-c', 'Release']; exit=1; ACs=['AC1', 'AC2', 'AC3', 'AC4', 'AC5']; output=verification/00d3397317f8.log",
    "c08af0608d89: cwd=C:\\Projects\\IndiaWorks; argv=['C:\\\\Program Files\\\\dotnet\\\\dotnet.EXE', 'build', 'IndiaWorks.slnx', '-c', 'Release']; exit=1; ACs=['AC1', 'AC2', 'AC3', 'AC4', 'AC5']; output=verification/c08af0608d89.log",
    "e7efa1b38298: cwd=C:\\Projects\\IndiaWorks; argv=['C:\\\\Program Files\\\\dotnet\\\\dotnet.EXE', 'build', 'IndiaWorks.slnx', '-c', 'Release']; exit=0; ACs=['AC1', 'AC2', 'AC3', 'AC4', 'AC5']; output=verification/e7efa1b38298.log",
    "1c79df34c01b: cwd=C:\\Projects\\IndiaWorks; argv=['C:\\\\Program Files\\\\dotnet\\\\dotnet.EXE', 'test', 'IndiaWorks.slnx', '-c', 'Release', '--no-build']; exit=0; ACs=['AC1', 'AC2', 'AC3', 'AC4', 'AC5']; output=verification/1c79df34c01b.log",
    "AC1: Verified/direct/source/sector/NIC/company-band filtering from projection: added OrganisationIndustryCodes, EmployerSectors, EmployeeBands, SourceTypes to JobSearchFilter and applied in JobSearchQueryEngine.Execute.",
    "AC2: Given valid dependency state and authorised actor, when execute Implement employer trust/source/sector/industry filters then expected result/state is returned and persisted where applicable: demonstrated by passing test suite (dotnet test) which includes various filter scenarios.",
    "AC3: No new parallel domain concept/table/API operation is introduced for an existing v7/v9 concept: extended existing JobSearchFilter and JobSearchInput records, no new tables or APIs created.",
    "AC4: Relevant automated tests pass and the story validation commands succeed: dotnet build and dotnet test both passed (proof IDs: e7efa1b38298 for build, 1c79df34c01b for tests).",
    "AC5: Logs/errors/search projections contain no forbidden secret/contact/identity data: no new logging or data exposure introduced; existing tests do not reveal any such issues."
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
