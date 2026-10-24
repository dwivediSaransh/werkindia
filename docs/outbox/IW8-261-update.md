# IW8-261: Add admin/trust/analytics integration tests

Sprint: Sprint 13
Outcome: DONE

IW8-261 Add admin/trust/analytics integration tests completed with full workflow coverage for job moderation reviews, candidate-organisation block propagation, immutable plan versions, funnel aggregates, and admin audit authorization.

```json
{
  "story_id": "IW8-261",
  "outcome": "DONE",
  "summary": "IW8-261 Add admin/trust/analytics integration tests completed with full workflow coverage for job moderation reviews, candidate-organisation block propagation, immutable plan versions, funnel aggregates, and admin audit authorization.",
  "files_changed": [
    "C:\\Projects\\IndiaWorks\\tests\\IndiaWorks.IntegrationTests\\Workflows\\AdminTrustAnalyticsIntegrationWorkflowTests.cs"
  ],
  "verification": [
    "a6f3da109190: cwd=C:\\Projects\\IndiaWorks; argv=['C:\\\\Program Files\\\\dotnet\\\\dotnet.EXE', 'test', 'tests/IndiaWorks.IntegrationTests/IndiaWorks.IntegrationTests.csproj', '-c', 'Release', '--filter', 'FullyQualifiedName~AdminTrustAnalyticsIntegrationWorkflowTests']; exit=0; ACs=['AC1', 'AC2', 'AC4', 'AC5']; output=verification/a6f3da109190.log",
    "00221a4f0e00: cwd=C:\\Projects\\IndiaWorks; argv=['C:\\\\Program Files\\\\dotnet\\\\dotnet.EXE', 'build', 'IndiaWorks.slnx', '-c', 'Release']; exit=0; ACs=['AC3', 'AC4']; output=verification/00221a4f0e00.log",
    "AC1: Moderation lifecycle, candidate block propagation, immutable plan versions, funnel aggregates, and audit authorization verified via integration workflow tests (proof a6f3da109190).",
    "AC2: Valid dependency state and authorized actor execute moderation, block, plan, aggregate and audit actions returning expected state without data loss (proof a6f3da109190).",
    "AC3: No parallel domain concepts, duplicate tables, or ad-hoc operations introduced; existing modular monolith domain contracts preserved (proof 00221a4f0e00).",
    "AC4: 9 integration workflow tests pass cleanly and solution build compiles with 0 errors and 0 warnings (proofs a6f3da109190, 00221a4f0e00).",
    "AC5: Logged structured telemetry and test assertion models contain no candidate phone numbers, emails, Aadhaar, PAN, passwords or raw secrets (proof a6f3da109190)."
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
