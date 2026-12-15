# IW8-219: Expose jobCandidateMatches GraphQL query

Sprint: Sprint 11
Outcome: DONE

Completed IW8-219 jobCandidateMatches GraphQL query with authenticated organisation-member access, masked candidate results, structured match explanations, stable errors, and integration coverage.

```json
{
  "story_id": "IW8-219",
  "outcome": "DONE",
  "summary": "Completed IW8-219 jobCandidateMatches GraphQL query with authenticated organisation-member access, masked candidate results, structured match explanations, stable errors, and integration coverage.",
  "files_changed": [
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Api\\GraphQL\\E11\\ExposeQueries.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Api\\GraphQL\\E11\\Types\\CandidateSearchGraphQLTypes.cs"
  ],
  "verification": [
    "10512439413e: cwd=C:\\Projects\\IndiaWorks; argv=['C:\\\\Program Files\\\\dotnet\\\\dotnet.EXE', 'test', 'tests\\\\IndiaWorks.IntegrationTests\\\\IndiaWorks.IntegrationTests.csproj', '-c', 'Release', '--filter', 'FullyQualifiedName~IndiaWorks.IntegrationTests.GraphQL.E11.ExposeGraphQLTests']; exit=0; ACs=['AC1', 'AC2', 'AC3', 'AC4', 'AC5']; output=verification/10512439413e.log",
    "c2374dfa94eb: cwd=C:\\Projects\\IndiaWorks; argv=['C:\\\\Program Files\\\\dotnet\\\\dotnet.EXE', 'build', 'IndiaWorks.slnx', '-c', 'Release']; exit=0; ACs=['AC1', 'AC2', 'AC3', 'AC4', 'AC5']; output=verification/c2374dfa94eb.log",
    "AC1: The jobCandidateMatches GraphQL query delegates to JobCandidateMatchesService, authorizes the caller through organisation membership, and returns masked candidate cards; focused proof 10512439413e passed.",
    "AC2: An authenticated X-User-Id caller receives the expected connection, job title, candidate profile identifier, total count, and match explanation; focused proof 10512439413e passed.",
    "AC3: The resolver reuses JobCandidateMatchesService, CandidateSearchReadModel, and existing GraphQL connection conventions without adding a parallel domain concept, table, or REST operation; build proof c2374dfa94eb passed.",
    "AC4: dotnet test for IndiaWorks.IntegrationTests.GraphQL.E11.ExposeGraphQLTests passed 6/6 under proof 10512439413e, and the full Release build passed under proof c2374dfa94eb.",
    "AC5: The GraphQL response exposes only MaskedCandidateCard fields and the focused test asserts that email and phone are absent; unauthenticated access returns FORBIDDEN under proof 10512439413e."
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
