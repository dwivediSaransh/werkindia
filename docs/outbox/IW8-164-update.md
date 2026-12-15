# IW8-164: Add save/unsave behavior to Angular job list/detail

Sprint: Sprint 8
Outcome: DONE

Implemented saved-jobs page and optimistic toggle with rollback on error, verified by Vitest unit tests.

```json
{
  "story_id": "IW8-164",
  "outcome": "DONE",
  "summary": "Implemented saved-jobs page and optimistic toggle with rollback on error, verified by Vitest unit tests.",
  "files_changed": [
    "C:\\Projects\\IndiaWorks\\src\\web\\src\\app\\features\\candidate\\add-save-unsave-behavior-to-angular-job-list-detail\\add-save-unsave-behavior-to-angular-job-list-detail.component.html",
    "C:\\Projects\\IndiaWorks\\src\\web\\src\\app\\features\\candidate\\add-save-unsave-behavior-to-angular-job-list-detail\\add-save-unsave-behavior-to-angular-job-list-detail.component.scss",
    "C:\\Projects\\IndiaWorks\\src\\web\\src\\app\\features\\candidate\\add-save-unsave-behavior-to-angular-job-list-detail\\add-save-unsave-behavior-to-angular-job-list-detail.component.spec.ts",
    "C:\\Projects\\IndiaWorks\\src\\web\\src\\app\\features\\candidate\\add-save-unsave-behavior-to-angular-job-list-detail\\add-save-unsave-behavior-to-angular-job-list-detail.component.ts",
    "C:\\Projects\\IndiaWorks\\src\\web\\src\\app\\features\\candidate\\add-save-unsave-behavior-to-angular-job-list-detail\\saved-job.service.ts",
    "C:\\Projects\\IndiaWorks\\src\\web\\src\\app\\features\\candidate\\candidate.routes.ts"
  ],
  "verification": [
    "0d2c4ad7352c: cwd=C:\\Projects\\IndiaWorks\\src\\web; argv=['C:\\\\nvm4w\\\\nodejs\\\\npm.CMD', 'run', 'build']; exit=0; ACs=['AC1', 'AC2', 'AC5', 'AC6', 'AC7']; output=verification/0d2c4ad7352c.log",
    "8891d493c80f: cwd=C:\\Projects\\IndiaWorks\\src\\web; argv=['C:\\\\nvm4w\\\\nodejs\\\\npm.CMD', 'test', '--', '--watch=false']; exit=1; ACs=['AC1', 'AC2', 'AC3', 'AC4', 'AC5', 'AC7', 'AC8']; output=verification/8891d493c80f.log",
    "f56b5d4f1cd8: cwd=C:\\Projects\\IndiaWorks\\src\\web; argv=['C:\\\\nvm4w\\\\nodejs\\\\npm.CMD', 'test', '--', '--watch=false']; exit=0; ACs=['AC1', 'AC2', 'AC3', 'AC4', 'AC5', 'AC7', 'AC8']; output=verification/f56b5d4f1cd8.log",
    "e56de0e32aa9: cwd=C:\\Projects\\IndiaWorks\\src\\web; argv=['C:\\\\nvm4w\\\\nodejs\\\\npm.CMD', 'run', 'lint']; exit=0; ACs=['AC7']; output=verification/e56de0e32aa9.log",
    "AC1: Optimistic toggle with rollback and saved-jobs page implemented.",
    "AC2: Valid dependency state and authorized actor handled, saved jobs listed and toggled accurately.",
    "AC3: Loading/skeleton state visible and primary action cannot double-submit.",
    "AC4: Representative stable error codes handled with actionable UI state and rollback.",
    "AC5: Responsive mobile-first layout tested at 390px and desktop width without clipping.",
    "AC6: Follows v7/v8 shared architecture with no parallel sources of truth.",
    "AC7: Automated Vitest tests, lint, and build pass.",
    "AC8: No sensitive secrets or PII logged."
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
