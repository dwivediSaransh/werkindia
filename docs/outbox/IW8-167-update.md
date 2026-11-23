# IW8-167: Configure Angular App Links/Universal Link compatible routes

Sprint: Sprint 8
Outcome: DONE

Configured Angular App Links/Universal Link compatible routes (/j/:code/:slug and /j/:code) resolving active jobs and graceful expired/closed states, verified with Vitest tests.

```json
{
  "story_id": "IW8-167",
  "outcome": "DONE",
  "summary": "Configured Angular App Links/Universal Link compatible routes (/j/:code/:slug and /j/:code) resolving active jobs and graceful expired/closed states, verified with Vitest tests.",
  "files_changed": [
    "C:\\Projects\\IndiaWorks\\src\\web\\src\\app\\app.routes.server.ts",
    "C:\\Projects\\IndiaWorks\\src\\web\\src\\app\\app.routes.ts",
    "C:\\Projects\\IndiaWorks\\src\\web\\src\\app\\features\\candidate\\configure-angular-app-links-universal-link-compatible-routes\\configure-angular-app-links-universal-link-compatible-routes.component.html",
    "C:\\Projects\\IndiaWorks\\src\\web\\src\\app\\features\\candidate\\configure-angular-app-links-universal-link-compatible-routes\\configure-angular-app-links-universal-link-compatible-routes.component.scss",
    "C:\\Projects\\IndiaWorks\\src\\web\\src\\app\\features\\candidate\\configure-angular-app-links-universal-link-compatible-routes\\configure-angular-app-links-universal-link-compatible-routes.component.spec.ts",
    "C:\\Projects\\IndiaWorks\\src\\web\\src\\app\\features\\candidate\\configure-angular-app-links-universal-link-compatible-routes\\configure-angular-app-links-universal-link-compatible-routes.component.ts"
  ],
  "verification": [
    "d6bf225ae0a7: cwd=C:\\Projects\\IndiaWorks\\src\\web; argv=['C:\\\\nvm4w\\\\nodejs\\\\npm.CMD', 'run', 'build']; exit=1; ACs=['AC1', 'AC2', 'AC5', 'AC6', 'AC7']; output=verification/d6bf225ae0a7.log",
    "db347ca080f5: cwd=C:\\Projects\\IndiaWorks\\src\\web; argv=['C:\\\\nvm4w\\\\nodejs\\\\npm.CMD', 'run', 'build']; exit=0; ACs=['AC1', 'AC2', 'AC5', 'AC6', 'AC7']; output=verification/db347ca080f5.log",
    "03a537de292c: cwd=C:\\Projects\\IndiaWorks\\src\\web; argv=['C:\\\\nvm4w\\\\nodejs\\\\npm.CMD', 'test', '--', '--watch=false']; exit=0; ACs=['AC1', 'AC2', 'AC3', 'AC4', 'AC5', 'AC7', 'AC8']; output=verification/03a537de292c.log",
    "15325ddadbd5: cwd=C:\\Projects\\IndiaWorks\\src\\web; argv=['C:\\\\nvm4w\\\\nodejs\\\\npm.CMD', 'run', 'lint']; exit=0; ACs=['AC7']; output=verification/15325ddadbd5.log",
    "AC1: Public /j/:code/:slug route opens job detail or graceful expired/closed state.",
    "AC2: Valid dependency state and authorized actor handled, public job resolution and navigation working cleanly.",
    "AC3: Loading/skeleton state visible and primary action cannot double-submit.",
    "AC4: Representative stable error codes handled with actionable UI state and retry capability.",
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
