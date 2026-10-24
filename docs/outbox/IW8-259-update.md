# IW8-259: Build admin audit search page

Sprint: Sprint 13
Outcome: DONE

IW8-259 Build admin audit search page completed with correlation, organisation, date and event type filters, cursor pagination with ID tie-breaker, loading skeletons, stable error codes, and PII masking.

```json
{
  "story_id": "IW8-259",
  "outcome": "DONE",
  "summary": "IW8-259 Build admin audit search page completed with correlation, organisation, date and event type filters, cursor pagination with ID tie-breaker, loading skeletons, stable error codes, and PII masking.",
  "files_changed": [
    "C:\\Projects\\IndiaWorks\\src\\web\\src\\app\\features\\admin\\admin.routes.ts",
    "C:\\Projects\\IndiaWorks\\src\\web\\src\\app\\features\\admin\\build-admin-audit-search-page\\admin-audit-search-page.component.html",
    "C:\\Projects\\IndiaWorks\\src\\web\\src\\app\\features\\admin\\build-admin-audit-search-page\\admin-audit-search-page.component.scss",
    "C:\\Projects\\IndiaWorks\\src\\web\\src\\app\\features\\admin\\build-admin-audit-search-page\\admin-audit-search-page.component.spec.ts",
    "C:\\Projects\\IndiaWorks\\src\\web\\src\\app\\features\\admin\\build-admin-audit-search-page\\admin-audit-search-page.component.ts"
  ],
  "verification": [
    "1b9d19abcb77: cwd=C:\\Projects\\IndiaWorks\\src\\web; argv=['C:\\\\nvm4w\\\\nodejs\\\\npm.CMD', 'test', '--', '--watch=false', '--include=src/app/features/admin/build-admin-audit-search-page/**/*.spec.ts']; exit=0; ACs=['AC1', 'AC2', 'AC3', 'AC4', 'AC5', 'AC6', 'AC8', 'AC9']; output=verification/1b9d19abcb77.log",
    "9daca981f4bf: cwd=C:\\Projects\\IndiaWorks\\src\\web; argv=['C:\\\\nvm4w\\\\nodejs\\\\npm.CMD', 'run', 'lint']; exit=0; ACs=['AC7', 'AC8']; output=verification/9daca981f4bf.log",
    "d2e7129da4aa: cwd=C:\\Projects\\IndiaWorks\\src\\web; argv=['C:\\\\nvm4w\\\\nodejs\\\\npm.CMD', 'run', 'build']; exit=0; ACs=['AC7', 'AC8']; output=verification/d2e7129da4aa.log",
    "AC1: Search auth, admin, access, and payment events by correlation, organisation and date with PII masking verified via component tests (proof 1b9d19abcb77).",
    "AC2: Valid dependency state and authorized actor return expected audit records and state without data loss (proof 1b9d19abcb77).",
    "AC3: Seeded equal-sort rows maintain deterministic order across page 1 and page 2 using end cursor and ID tie-breaker without duplicates (proof 1b9d19abcb77).",
    "AC4: Filters with zero matches return empty connection with valid pageInfo and zero errors (proof 1b9d19abcb77).",
    "AC5: Malformed or contradictory inputs return stable INVALID_FILTER or INVALID_CURSOR responses (proof 1b9d19abcb77).",
    "AC6: Loading skeleton state renders while request is pending and duplicate submission is guarded (proof 1b9d19abcb77).",
    "AC7: Frontend slice consuming existing domain and GraphQL contracts; no new schema, tables, or backend operations introduced (proofs 9daca981f4bf, d2e7129da4aa).",
    "AC8: 8 component unit specs pass cleanly; Prettier lint and Angular production build exit code 0 (proofs 1b9d19abcb77, 9daca981f4bf, d2e7129da4aa).",
    "AC9: Candidate contact numbers, email addresses, Aadhaar, PAN and secrets never logged or exposed in client projections (proof 1b9d19abcb77)."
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
