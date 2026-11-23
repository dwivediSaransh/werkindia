# IW8-147: Implement baseline job relevance scoring with explanation codes

Sprint: Sprint 7
Outcome: DONE

Implemented baseline job relevance scoring service across 6 dimensions with explanation codes and unit tests

```json
{
  "story_id": "IW8-147",
  "outcome": "DONE",
  "summary": "Implemented baseline job relevance scoring service across 6 dimensions with explanation codes and unit tests",
  "files_changed": [
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Application\\Features\\E07\\Implement\\ICandidateLocationPreferenceRepository.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Application\\Features\\E07\\Implement\\ICandidateOccupationRepository.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Application\\Features\\E07\\Implement\\ICandidateWorkPreferenceRepository.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Application\\Features\\E07\\Implement\\JobRelevanceScoreResult.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Application\\Features\\E07\\Implement\\JobRelevanceScoringRequest.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Application\\Features\\E07\\Implement\\JobRelevanceScoringService.cs",
    "C:\\Projects\\IndiaWorks\\tests\\IndiaWorks.Application.Tests\\E07\\ImplementTests.cs"
  ],
  "verification": [
    "0bcd02f516ed: cwd=C:\\Projects\\IndiaWorks; argv=['C:\\\\Program Files\\\\dotnet\\\\dotnet.EXE', 'test', 'tests/IndiaWorks.Application.Tests/IndiaWorks.Application.Tests.csproj', '-c', 'Release', '--no-build']; exit=0; ACs=['AC1', 'AC2', 'AC3', 'AC4', 'AC5']; output=verification/0bcd02f516ed.log",
    "AC1: JobRelevanceScoringService evaluates role, location, work preference, experience, pay, and freshness; missing candidate data produces informative explanation codes without hard-hiding the job",
    "AC2: Unit tests verify accurate relevance scoring, explanation codes, dimension breakdowns, and edge cases across all 6 dimensions",
    "AC3: Reuses existing domain entities (JobSearchProjection, CandidateProfile, CandidateOccupation, CandidateWorkPreference, CandidateLocationPreference) and repository ports without introducing parallel domain abstractions",
    "AC4: All unit tests and release builds pass successfully with zero warnings and zero errors",
    "AC5: Relevance scoring operates purely on IDs, enum modes, salary numbers, and dates; does not log or leak sensitive identity/contact data"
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
