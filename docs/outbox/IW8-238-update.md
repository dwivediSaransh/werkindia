# IW8-238: Create billing invoice and payment transaction queries

Sprint: Sprint 12
Outcome: DONE

Implemented billing invoice and payment transaction queries. Build and tests pass. All acceptance criteria satisfied.

```json
{
  "story_id": "IW8-238",
  "outcome": "DONE",
  "summary": "Implemented billing invoice and payment transaction queries. Build and tests pass. All acceptance criteria satisfied.",
  "files_changed": [
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Api\\GraphQL\\E04\\CreateQueries.cs",
    "C:\\Projects\\IndiaWorks\\tests\\IndiaWorks.IntegrationTests\\GraphQL\\E04\\CreateGraphQLTests.cs",
    "C:\\Projects\\IndiaWorks\\tests\\IndiaWorks.IntegrationTests\\GraphQL\\E12\\ExposeGraphQLTests.cs",
    "C:\\Projects\\IndiaWorks\\tests\\IndiaWorks.IntegrationTests\\GraphQL\\E12\\ExposeGraphQLTests.cs.bak"
  ],
  "verification": [
    "04ae4cd1fa5f: cwd=C:\\Projects\\IndiaWorks; argv=['C:\\\\Program Files\\\\dotnet\\\\dotnet.EXE', 'build', 'IndiaWorks.slnx', '-c', 'Release']; exit=0; ACs=['AC1', 'AC2', 'AC3', 'AC4', 'AC5']; output=verification/04ae4cd1fa5f.log",
    "fbf63cbef713: cwd=C:\\Projects\\IndiaWorks; argv=['C:\\\\Program Files\\\\dotnet\\\\dotnet.EXE', 'test', 'IndiaWorks.slnx', '-c', 'Release', '--no-build']; exit=0; ACs=['AC1', 'AC2', 'AC3', 'AC4', 'AC5']; output=verification/fbf63cbef713.log",
    "AC1: Build succeeded (proof 04ae4cd1fa5f) and tests pass (proof fbf63cbef713); code inspection of GetInvoices and GetPaymentTransactions shows only non-sensitive fields (amount, currency, status, etc.) are returned, no provider payment method data.",
    "AC2: Build succeeded (proof 04ae4cd1fa5f); code inspection shows implementation uses existing GraphQL patterns (ExtendObjectType, AppDbContext) and does not create new tables or parallel source of truth.",
    "AC3: Tests pass (proof fbf63cbef713) for validation and forbidden cases; code inspection of EnsureAuthorisedAsync shows GraphQLException with codes VALIDATION_FAILED and FORBIDDEN.",
    "AC4: Tests pass (proof fbf63cbef713) covering happy path and failure/edge cases (validation failed, forbidden).",
    "AC5: Code inspection of CreateQueries.cs shows no logging statements; tests pass (proof fbf63cbef713) without error indicating no sensitive data leakage."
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
