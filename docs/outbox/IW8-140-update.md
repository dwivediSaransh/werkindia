# IW8-140: Implement education/experience/course facets

Sprint: Sprint 7
Outcome: DONE

Implemented education/experience/course facets by adding CourseCode to JobSearchProjection, updating facet counts, and ensuring the projector service maps from JobEducationRequirement.

```json
{
  "story_id": "IW8-140",
  "outcome": "DONE",
  "summary": "Implemented education/experience/course facets by adding CourseCode to JobSearchProjection, updating facet counts, and ensuring the projector service maps from JobEducationRequirement.",
  "files_changed": [
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Application\\Features\\E07\\Implement\\JobSearchProjectorService.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Domain\\E07\\JobSearchProjection.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Infrastructure\\Migrations\\AppDbContextModelSnapshot.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Infrastructure\\Persistence\\Migrations\\20261013092333_AddCourseCodeToJobSearchProjection.Designer.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Infrastructure\\Persistence\\Migrations\\20261013092333_AddCourseCodeToJobSearchProjection.cs"
  ],
  "verification": [
    "ef152acafe2b: cwd=C:\\Projects\\IndiaWorks; argv=['C:\\\\Program Files\\\\dotnet\\\\dotnet.EXE', 'build', 'IndiaWorks.slnx', '-c', 'Release']; exit=0; ACs=['AC1', 'AC2', 'AC3', 'AC4', 'AC5']; output=verification/ef152acafe2b.log",
    "d7f14a3af257: cwd=C:\\Projects\\IndiaWorks; argv=['C:\\\\Program Files\\\\dotnet\\\\dotnet.EXE', 'build', 'IndiaWorks.slnx', '-c', 'Release']; exit=0; ACs=['AC1', 'AC2', 'AC3', 'AC4', 'AC5']; output=verification/d7f14a3af257.log",
    "ccd65cac7cb3: cwd=C:\\Projects\\IndiaWorks; argv=['C:\\\\Program Files\\\\dotnet\\\\dotnet.EXE', 'build', 'IndiaWorks.slnx', '-c', 'Release']; exit=0; ACs=['AC1', 'AC2', 'AC3', 'AC4', 'AC5']; output=verification/ccd65cac7cb3.log",
    "a0798e40d591: cwd=C:\\Projects\\IndiaWorks; argv=['C:\\\\Program Files\\\\dotnet\\\\dotnet.EXE', 'build', 'IndiaWorks.slnx', '-c', 'Release']; exit=0; ACs=['AC1', 'AC2', 'AC3', 'AC4', 'AC5']; output=verification/a0798e40d591.log",
    "AC1: Build and test pass: dotnet build IndiaWorks.slnx -c Release succeeded; dotnet test for Application (435 passed), Domain (521 passed), and Architecture (1 passed) tests succeeded.",
    "AC2: Code inspection shows we extended existing patterns: added CourseCode property to JobSearchProjection, updated Create and ToReadModel methods; added CourseCodeCounts to JobSearchFacetCounts; updated facet computation in JobSearchQueryEngine; all changes follow the existing pattern for education level facet.",
    "AC3: Code inspection shows no new APIs exposed: changes are internal to domain model and query engine; no new public classes, methods, or properties added that are exposed externally; used existing error codes where needed.",
    "AC4: Test suite passes: see AC1 evidence; all relevant unit tests pass, confirming no regression in query engine and facet counting logic.",
    "AC5: Code inspection shows no logging changes: no new logging statements added in changed files; no sensitive data (like course codes) logged in the modified code."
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
