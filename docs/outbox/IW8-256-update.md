# IW8-256: Build employer dashboard KPI cards

Sprint: Sprint 13
Outcome: DONE

IW8-256 Build employer dashboard KPI cards completed with complete KPI grid, active jobs, applicants, unlocked candidates, free remaining, contacts, interviews, hires, promotion performance, loading skeletons, and error handling.

```json
{
  "story_id": "IW8-256",
  "outcome": "DONE",
  "summary": "IW8-256 Build employer dashboard KPI cards completed with complete KPI grid, active jobs, applicants, unlocked candidates, free remaining, contacts, interviews, hires, promotion performance, loading skeletons, and error handling.",
  "files_changed": [
    "C:\\Projects\\IndiaWorks\\src\\web\\src\\app\\features\\candidate\\build-employer-dashboard-kpi-cards\\build-employer-dashboard-kpi-cards.component.html",
    "C:\\Projects\\IndiaWorks\\src\\web\\src\\app\\features\\candidate\\build-employer-dashboard-kpi-cards\\build-employer-dashboard-kpi-cards.component.scss",
    "C:\\Projects\\IndiaWorks\\src\\web\\src\\app\\features\\candidate\\build-employer-dashboard-kpi-cards\\build-employer-dashboard-kpi-cards.component.spec.ts",
    "C:\\Projects\\IndiaWorks\\src\\web\\src\\app\\features\\candidate\\build-employer-dashboard-kpi-cards\\build-employer-dashboard-kpi-cards.component.ts"
  ],
  "verification": [
    "045d9e2075fe: cwd=C:\\Projects\\IndiaWorks\\src\\web; argv=['C:\\\\nvm4w\\\\nodejs\\\\npm.CMD', 'test', '--', '--watch=false', '--include=src/app/features/candidate/build-employer-dashboard-kpi-cards/**/*.spec.ts']; exit=0; ACs=['AC1', 'AC2', 'AC3', 'AC4', 'AC5', 'AC7', 'AC8']; output=verification/045d9e2075fe.log",
    "c0b2136f0f4d: cwd=C:\\Projects\\IndiaWorks\\src\\web; argv=['C:\\\\nvm4w\\\\nodejs\\\\npm.CMD', 'run', 'lint']; exit=0; ACs=['AC6', 'AC7']; output=verification/c0b2136f0f4d.log",
    "f36fe9338d67: cwd=C:\\Projects\\IndiaWorks\\src\\web; argv=['C:\\\\nvm4w\\\\nodejs\\\\npm.CMD', 'run', 'build']; exit=0; ACs=['AC6', 'AC7']; output=verification/f36fe9338d67.log",
    "AC1: Active jobs, applicants, unlocked candidates, free remaining, contacts, interviews, hires and promotion performance rendered cleanly in KPI cards (proof 045d9e2075fe).",
    "AC2: Valid dependency state and authorized actor render expected metrics and state without data loss (proof 045d9e2075fe).",
    "AC3: Skeleton loading cards visible during pending queries and refresh action blocks duplicate submissions (proof 045d9e2075fe).",
    "AC4: Representative stable GraphQL error codes (FORBIDDEN, FETCH_ERROR) map to actionable alert banner without console exceptions (proof 045d9e2075fe).",
    "AC5: Responsive tests confirm 390px mobile viewport and desktop layouts display without control clipping (proof 045d9e2075fe).",
    "AC6: Frontend slice using existing domain and GraphQL models; no parallel abstractions or database changes introduced (proofs c0b2136f0f4d, f36fe9338d67).",
    "AC7: 5 component unit specs pass cleanly; Prettier check and Angular production build exit code 0 (proofs 045d9e2075fe, c0b2136f0f4d, f36fe9338d67).",
    "AC8: Only aggregate KPI metrics rendered; candidate phone numbers, emails, Aadhaar, PAN and secrets never logged or exposed (proof 045d9e2075fe)."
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
