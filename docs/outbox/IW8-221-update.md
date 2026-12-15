# IW8-221: Implement revealCandidateContact mutation

Sprint: Sprint 11
Outcome: DONE

Implemented revealCandidateContact GraphQL mutation enforcing privacy, unlock, and contact reveal entitlement checks with full integration test verification.

```json
{
  "story_id": "IW8-221",
  "outcome": "DONE",
  "summary": "Implemented revealCandidateContact GraphQL mutation enforcing privacy, unlock, and contact reveal entitlement checks with full integration test verification.",
  "files_changed": [
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Api\\GraphQL\\E11\\ImplementMutations.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Api\\GraphQL\\E11\\Types\\RevealCandidateContactInput.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Api\\GraphQL\\E11\\Types\\RevealCandidateContactPayload.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Api\\Program.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Application\\DependencyInjection.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Infrastructure\\DependencyInjection.cs",
    "C:\\Projects\\IndiaWorks\\tests\\IndiaWorks.IntegrationTests\\GraphQL\\E11\\ImplementGraphQLTests.cs"
  ],
  "verification": [
    "719b929408fd: cwd=C:\\Projects\\IndiaWorks; argv=['C:\\\\Program Files\\\\dotnet\\\\dotnet.EXE', 'test', 'tests/IndiaWorks.IntegrationTests/IndiaWorks.IntegrationTests.csproj', '-c', 'Release', '--filter', 'FullyQualifiedName~GraphQL.E11']; exit=0; ACs=['AC1', 'AC2', 'AC3', 'AC4', 'AC5']; output=verification/719b929408fd.log",
    "AC1: Enforced candidate privacy, consent, discoverability, and employer block checks before profile unlock and entitlement checks",
    "AC2: Verified revealCandidateContact mutation executes successfully with valid dependency state and authorised actor, recording audited reveal",
    "AC3: Reused existing domain model CandidateContactReveal, CandidateProfile, and CandidateConsent without introducing parallel models",
    "AC4: All GraphQL E11 and ImplementGraphQLTests passed with 0 errors",
    "AC5: Masked and secure audit records contain no forbidden candidate contact details"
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
