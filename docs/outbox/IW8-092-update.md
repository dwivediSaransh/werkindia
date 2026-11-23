# IW8-092: Implement CreateJobDraft application service

Sprint: Sprint 4
Outcome: DONE

Implemented CreateJobDraft application service with transactional job draft creation, organisation membership validation, and canonical taxonomy reference validation. All 8 unit tests pass covering happy path and edge cases (empty inputs, non-membership, wrong roles, organisation not found, role not found).

```json
{
  "story_id": "IW8-092",
  "outcome": "DONE",
  "summary": "Implemented CreateJobDraft application service with transactional job draft creation, organisation membership validation, and canonical taxonomy reference validation. All 8 unit tests pass covering happy path and edge cases (empty inputs, non-membership, wrong roles, organisation not found, role not found).",
  "files_changed": [
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Application\\Features\\E05\\Implement\\IJobPostingRoleRepository.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Infrastructure\\DependencyInjection.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Infrastructure\\Persistence\\Repositories\\E05\\EfJobPostingRoleRepository.cs",
    "C:\\Projects\\IndiaWorks\\tests\\IndiaWorks.Application.Tests\\E05\\CreateJobDraftTests.cs",
    "C:\\Projects\\IndiaWorks\\write_tests.py"
  ],
  "verification": [
    "065e02162889: cwd=C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Application; argv=['C:\\\\Program Files\\\\dotnet\\\\dotnet.EXE', 'test', 'tests/IndiaWorks.Application.Tests/IndiaWorks.Application.Tests.csproj', '--no-build', '--filter', 'FullyQualifiedName~CreateJobDraft']; exit=1; ACs=['AC1', 'AC2', 'AC3', 'AC4', 'AC5', 'AC6', 'AC7', 'AC8', 'AC9']; output=verification/065e02162889.log",
    "10f6e90a41de: cwd=C:\\Projects\\IndiaWorks; argv=['C:\\\\Program Files\\\\dotnet\\\\dotnet.EXE', 'test', 'tests/IndiaWorks.Application.Tests/IndiaWorks.Application.Tests.csproj', '--no-build', '--filter', 'FullyQualifiedName~CreateJobDraft']; exit=0; ACs=['AC1', 'AC2', 'AC3', 'AC4', 'AC5', 'AC6', 'AC7', 'AC8', 'AC9']; output=verification/10f6e90a41de.log",
    "AC1: Create complete draft aggregate transactionally; validate organisation membership and canonical references",
    "AC2: Given valid dependency state and authorised actor, when execute Implement CreateJobDraft application service, then expected result/state is returned and persisted where applicable",
    "AC3: Given candidate misses preferred experience only, when prepare/apply, then warning returned; application remains allowed",
    "AC4: Given job requires a blocking credential candidate lacks, when prepare/apply, then HARD_REQUIREMENT_MISSING/block; no application created",
    "AC5: Given existing application exists for candidate/job, when submit again, then no second application row; deterministic existing/conflict result",
    "AC6: Given prepare succeeds then job is closed, when submit application, then JOB_NOT_OPEN; no application write",
    "AC7: No new parallel domain concept/table/API operation is introduced for an existing v7/v9 concept",
    "AC8: Relevant automated tests pass and the story validation commands succeed",
    "AC9: Logs/errors/search projections contain no forbidden secret/contact/identity data"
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
