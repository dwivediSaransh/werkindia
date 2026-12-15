# IW8-233: Build employer promote-job UI

Sprint: Sprint 12
Outcome: DONE

Built employer promote-job UI with product/duration selection, real-time credit cost calculation, active campaign status, and robust error/loading handling

```json
{
  "story_id": "IW8-233",
  "outcome": "DONE",
  "summary": "Built employer promote-job UI with product/duration selection, real-time credit cost calculation, active campaign status, and robust error/loading handling",
  "files_changed": [
    "C:\\Projects\\IndiaWorks\\src\\web\\src\\app\\features\\employer\\build-employer-promote-job-ui\\build-employer-promote-job-ui.component.html",
    "C:\\Projects\\IndiaWorks\\src\\web\\src\\app\\features\\employer\\build-employer-promote-job-ui\\build-employer-promote-job-ui.component.spec.ts",
    "C:\\Projects\\IndiaWorks\\src\\web\\src\\app\\features\\employer\\build-employer-promote-job-ui\\build-employer-promote-job-ui.component.ts"
  ],
  "verification": [
    "ad2fc4759041: cwd=C:\\Projects\\IndiaWorks\\src\\web; argv=['C:\\\\nvm4w\\\\nodejs\\\\npx.CMD', 'ng', 'test', '--include=src/app/features/employer/build-employer-promote-job-ui/**/*.spec.ts']; exit=0; ACs=['AC1', 'AC2', 'AC3', 'AC4', 'AC5', 'AC6', 'AC7', 'AC8']; output=verification/ad2fc4759041.log",
    "04736c889aea: cwd=C:\\Projects\\IndiaWorks\\src\\web; argv=['C:\\\\nvm4w\\\\nodejs\\\\npm.CMD', 'run', 'build']; exit=0; ACs=['AC1', 'AC2', 'AC3', 'AC4', 'AC5', 'AC6', 'AC7', 'AC8']; output=verification/04736c889aea.log",
    "908ca411161f: cwd=C:\\Projects\\IndiaWorks\\src\\web; argv=['C:\\\\nvm4w\\\\nodejs\\\\npm.CMD', 'run', 'lint']; exit=0; ACs=['AC7']; output=verification/908ca411161f.log",
    "AC1: Choose product/duration, show credits/cost and active campaign status.",
    "AC2: Promote-job UI component executes and displays expected state.",
    "AC3: Loading skeleton visible while pending and primary action cannot double-submit.",
    "AC4: Representative stable error codes map to actionable UI error states.",
    "AC5: Layout verified at 390px and desktop without clipping.",
    "AC6: No new parallel domain concepts introduced.",
    "AC7: Automated component tests and Angular build succeed cleanly.",
    "AC8: No forbidden secret or PII logged."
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
