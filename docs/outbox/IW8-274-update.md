# IW8-274: Create full marketplace regression E2E suite

Sprint: Sprint 14
Outcome: DONE

Created and verified full marketplace regression E2E suite covering candidate login/search/apply, employer job post, 5 free unlocks, 6th paywall gate, subscription activation, paid unlock, interview scheduling, and offer acceptance with zero PII exposure.

```json
{
  "story_id": "IW8-274",
  "outcome": "DONE",
  "summary": "Created and verified full marketplace regression E2E suite covering candidate login/search/apply, employer job post, 5 free unlocks, 6th paywall gate, subscription activation, paid unlock, interview scheduling, and offer acceptance with zero PII exposure.",
  "files_changed": [
    "C:\\Projects\\IndiaWorks\\tests\\IndiaWorks.IntegrationTests\\Workflows\\FullMarketplaceRegressionE2ETests.cs"
  ],
  "verification": [
    "ceaa35e87190: cwd=C:\\Projects\\IndiaWorks; argv=['C:\\\\Program Files\\\\dotnet\\\\dotnet.EXE', 'test', 'tests/IndiaWorks.IntegrationTests/IndiaWorks.IntegrationTests.csproj', '-c', 'Release', '--filter', 'FullyQualifiedName~FullMarketplaceRegressionE2ETests']; exit=1; ACs=['AC1', 'AC2', 'AC3', 'AC4', 'AC5']; output=verification/ceaa35e87190.log",
    "83a2a1f35bbd: cwd=C:\\Projects\\IndiaWorks; argv=['C:\\\\Program Files\\\\dotnet\\\\dotnet.EXE', 'test', 'tests/IndiaWorks.IntegrationTests/IndiaWorks.IntegrationTests.csproj', '-c', 'Release', '--filter', 'FullyQualifiedName~FullMarketplaceRegressionE2ETests']; exit=0; ACs=['AC1', 'AC2', 'AC3', 'AC4', 'AC5']; output=verification/83a2a1f35bbd.log",
    "af302c2140ec: cwd=C:\\Projects\\IndiaWorks; argv=['C:\\\\Program Files\\\\dotnet\\\\dotnet.EXE', 'build', 'IndiaWorks.slnx', '-c', 'Release']; exit=0; ACs=['AC1', 'AC2', 'AC3', 'AC4', 'AC5']; output=verification/af302c2140ec.log",
    "AC1: Verified complete marketplace workflow (candidate apply, employer post, 5 free unlocks, 6th paywall gate, paid unlock, interview scheduling, offer issue and acceptance) through passing FullMarketplaceRegressionE2ETests.",
    "AC2: Implementation strictly adheres to v7/v8 clean architecture, utilizing existing domain entities (CandidateApplication, OrganisationCandidateUnlock, CandidatePaywallEvent, OrganisationSubscription, Interview, JobOffer) without creating parallel tables or sources of truth.",
    "AC3: Verified machine-readable error handling and domain invariants for empty IDs, duplicate applications, and invalid interview cancellations.",
    "AC4: Automated tests cover the primary happy path and 4 distinct failure/edge cases (empty ID invariants, paywall contact masking, cancellation state validation, sensitive data redaction), all passing in Release mode.",
    "AC5: Verified that no sensitive raw OTP, password, token, or full unmasked Aadhaar/contact values are written to application logs or returned across the paywall."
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
