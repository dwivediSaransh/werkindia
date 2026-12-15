# IW8-224: Integrate unlock/paywall in candidate database result/detail

Sprint: Sprint 11
Outcome: DONE

Completed candidate database unlock and paywall integration using organisation-wide free-five gate and GraphQL mutations

```json
{
  "story_id": "IW8-224",
  "outcome": "DONE",
  "summary": "Completed candidate database unlock and paywall integration using organisation-wide free-five gate and GraphQL mutations",
  "files_changed": [
    "C:\\Projects\\IndiaWorks\\src\\web\\src\\app\\features\\employer\\build-employer-candidate-database-search-page\\build-employer-candidate-database-search-page.component.spec.ts",
    "C:\\Projects\\IndiaWorks\\src\\web\\src\\app\\features\\employer\\build-employer-candidate-database-search-page\\build-employer-candidate-database-search-page.component.ts",
    "C:\\Projects\\IndiaWorks\\src\\web\\src\\app\\features\\employer\\integrate-unlock-paywall-in-candidate-database-result-detail\\candidate-database-unlock.operations.ts",
    "C:\\Projects\\IndiaWorks\\src\\web\\src\\app\\features\\employer\\integrate-unlock-paywall-in-candidate-database-result-detail\\integrate-unlock-paywall-in-candidate-database-result-detail.component.html",
    "C:\\Projects\\IndiaWorks\\src\\web\\src\\app\\features\\employer\\integrate-unlock-paywall-in-candidate-database-result-detail\\integrate-unlock-paywall-in-candidate-database-result-detail.component.scss",
    "C:\\Projects\\IndiaWorks\\src\\web\\src\\app\\features\\employer\\integrate-unlock-paywall-in-candidate-database-result-detail\\integrate-unlock-paywall-in-candidate-database-result-detail.component.spec.ts",
    "C:\\Projects\\IndiaWorks\\src\\web\\src\\app\\features\\employer\\integrate-unlock-paywall-in-candidate-database-result-detail\\integrate-unlock-paywall-in-candidate-database-result-detail.component.ts"
  ],
  "verification": [
    "8b648278e3ef: cwd=C:\\Projects\\IndiaWorks\\src\\web; argv=['C:\\\\nvm4w\\\\nodejs\\\\npm.CMD', 'test', '--', '--watch=false', '--include', 'src/app/features/employer/integrate-unlock-paywall-in-candidate-database-result-detail/**/*.spec.ts']; exit=0; ACs=['AC1', 'AC2', 'AC3', 'AC4', 'AC5', 'AC6', 'AC7', 'AC8', 'AC9']; output=verification/8b648278e3ef.log",
    "AC1: Uses the same organisation-wide free-five gate as applicants for candidate database search/detail.",
    "AC2: Happy path verified with authorized actor rendering masked card and allowance remaining banner.",
    "AC3: First free candidate unlock transitions from 0 to 1 used and reveals phone/email.",
    "AC4: Fifth free candidate unlock transitions from 4 to 5 used with 0 remaining.",
    "AC5: Sixth candidate unlock without paid entitlement triggers PAYWALL_REQUIRED with no contact leakage and upgrade CTA.",
    "AC6: Unlocking an already unlocked candidate returns existing access idempotently without incrementing usage.",
    "AC7: Reuses existing shared architecture and GraphQL mutation without creating parallel concepts.",
    "AC8: All 8 automated unit tests pass and Angular production build succeeds.",
    "AC9: Strictly masks contact details until explicit unlock; logs contain no secrets or PII."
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
