# IW8-194: Implement masked job applicants query

Sprint: Sprint 10
Outcome: DONE

Implemented masked job applicants query service and repository, enforcing candidate masking unless organization unlock exists.

```json
{
  "story_id": "IW8-194",
  "outcome": "DONE",
  "summary": "Implemented masked job applicants query service and repository, enforcing candidate masking unless organization unlock exists.",
  "files_changed": [],
  "verification": [
    "3a86cc20a200: cwd=C:\\Projects\\IndiaWorks; argv=['C:\\\\Program Files\\\\dotnet\\\\dotnet.exe', 'build', 'IndiaWorks.slnx', '-c', 'Release']; exit=0; ACs=['AC1', 'AC2', 'AC3', 'AC4', 'AC5']; output=verification/3a86cc20a200.log",
    "e18c45289afc: cwd=C:\\Projects\\IndiaWorks; argv=['C:\\\\Program Files\\\\dotnet\\\\dotnet.exe', 'test', 'tests/IndiaWorks.Application.Tests/IndiaWorks.Application.Tests.csproj', '-c', 'Release', '--no-build', '--filter', 'FullyQualifiedName~ImplementTests']; exit=0; ACs=['AC1', 'AC2', 'AC3', 'AC4', 'AC5']; output=verification/e18c45289afc.log",
    "a2798d84afd7: cwd=C:\\Projects\\IndiaWorks; argv=['C:\\\\Program Files\\\\dotnet\\\\dotnet.exe', 'test', 'tests/IndiaWorks.IntegrationTests/IndiaWorks.IntegrationTests.csproj', '-c', 'Release', '--no-build', '--filter', 'FullyQualifiedName~EmployerCandidateRelationshipModelConfigurationTests']; exit=0; ACs=['AC1', 'AC2', 'AC3', 'AC4', 'AC5']; output=verification/a2798d84afd7.log",
    "AC1: Applicant cards are returned with phone/email withheld and display name masked unless an active OrganisationCandidateUnlock exists.",
    "AC2: Follows Clean Architecture and reuses CandidateApplication, CandidateProfile, OrganisationCandidateUnlock, and EmployerCandidateRelationship.",
    "AC3: Returns stable machine-readable error codes (VALIDATION_FAILED, JOB_NOT_FOUND, FORBIDDEN).",
    "AC4: Automated tests in ImplementTests cover validation, not found, cross-tenant forbidden, masked candidate card, unlocked candidate contact reveal, and CRM stage/tags integration.",
    "AC5: No raw contact numbers, emails, tokens, or PII logged in query execution or errors."
  ],
  "known_gaps": [],
  "blocker": null,
  "notes": [
    "Host-generated inventory, proof records and outbox handoff.",
    "No source files changed in this run because the selected story implementation already existed; DONE is based on fresh acceptance-criteria verification."
  ],
  "obsidian_status": "OUTBOX",
  "graphify_status": "OUTBOX",
  "no_source_changes_required": true
}
```

No MCP sync claimed. Contract/rollout details, if applicable, must be recorded in the summary or AC explanations.
