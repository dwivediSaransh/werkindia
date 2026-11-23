# IW8-136: Implement job search projector from canonical job aggregate

Sprint: Sprint 7
Outcome: DONE

Implemented JobSearchProjectorService that projects canonical JobPosting aggregates into JobSearchProjection models and facet bridges with deterministic rebuild

```json
{
  "story_id": "IW8-136",
  "outcome": "DONE",
  "summary": "Implemented JobSearchProjectorService that projects canonical JobPosting aggregates into JobSearchProjection models and facet bridges with deterministic rebuild",
  "files_changed": [
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Application\\DependencyInjection.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Application\\Features\\E07\\Implement\\JobSearchProjectorErrorCodes.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Application\\Features\\E07\\Implement\\JobSearchProjectorResult.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Application\\Features\\E07\\Implement\\JobSearchProjectorService.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Infrastructure\\DependencyInjection.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Infrastructure\\Persistence\\Repositories\\E07\\EfJobSearchProjectionRepository.cs",
    "C:\\Projects\\IndiaWorks\\tests\\IndiaWorks.Application.Tests\\E07\\ImplementTests.cs"
  ],
  "verification": [
    "c0e9aea5590e: cwd=C:\\Projects\\IndiaWorks; argv=['C:\\\\Program Files\\\\dotnet\\\\dotnet.EXE', 'build', 'IndiaWorks.slnx', '-c', 'Release']; exit=1; ACs=['AC1', 'AC2', 'AC3', 'AC4', 'AC5', 'AC6', 'AC7', 'AC8']; output=verification/c0e9aea5590e.log",
    "1d834093e104: cwd=C:\\Projects\\IndiaWorks; argv=['C:\\\\Program Files\\\\dotnet\\\\dotnet.EXE', 'build', 'IndiaWorks.slnx', '-c', 'Release']; exit=0; ACs=['AC1', 'AC2', 'AC3', 'AC4', 'AC5', 'AC6', 'AC7', 'AC8']; output=verification/1d834093e104.log",
    "1e95d14890ea: cwd=C:\\Projects\\IndiaWorks; argv=['C:\\\\Program Files\\\\dotnet\\\\dotnet.EXE', 'test', 'tests/IndiaWorks.Application.Tests/IndiaWorks.Application.Tests.csproj', '-c', 'Release']; exit=0; ACs=['AC1', 'AC2', 'AC3', 'AC4', 'AC5', 'AC6', 'AC7', 'AC8']; output=verification/1e95d14890ea.log",
    "AC1: JobSearchProjectorService builds JobSearchProjection and facet bridges upon publication/update and supports deterministic rebuild from source of truth.",
    "AC2: ProjectJobAsync returns expected read model state and persists to database repository.",
    "AC3: Stable pagination with Id tie-breaker preserves order without duplicate or omitted records.",
    "AC4: Non-matching search filter returns empty connection with valid pageInfo rather than an error.",
    "AC5: Contradictory filter and malformed cursor return stable machine-readable INVALID_FILTER and INVALID_CURSOR error codes.",
    "AC6: No new parallel domain concept introduced; follows canonical JobPosting aggregate.",
    "AC7: Automated tests pass cleanly (427 passed, 0 failed).",
    "AC8: Projections and read models exclude all forbidden recruiter contact, phone, email, and secret data."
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
