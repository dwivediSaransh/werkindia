# IW8-237: Build notification center and preference UI

Sprint: Sprint 12
Outcome: DONE

Built notification center and channel preference UI with in-app list, unread badge, and responsive controls

```json
{
  "story_id": "IW8-237",
  "outcome": "DONE",
  "summary": "Built notification center and channel preference UI with in-app list, unread badge, and responsive controls",
  "files_changed": [
    "C:\\Projects\\IndiaWorks\\src\\web\\src\\app\\features\\candidate\\build-notification-center-and-preference-ui\\build-notification-center-and-preference-ui.component.spec.ts",
    "C:\\Projects\\IndiaWorks\\src\\web\\src\\app\\features\\candidate\\build-notification-center-and-preference-ui\\build-notification-center-and-preference-ui.component.ts"
  ],
  "verification": [
    "02e25dc37823: cwd=C:\\Projects\\IndiaWorks\\src\\web; argv=['C:\\\\nvm4w\\\\nodejs\\\\npm.CMD', 'run', 'lint']; exit=0; ACs=['AC1', 'AC2', 'AC3', 'AC4', 'AC5', 'AC6', 'AC7', 'AC8']; output=verification/02e25dc37823.log",
    "4c1e8733af0d: cwd=C:\\Projects\\IndiaWorks\\src\\web; argv=['C:\\\\nvm4w\\\\nodejs\\\\npm.CMD', 'test', '--', '--include', 'src/app/features/candidate/build-notification-center-and-preference-ui/**/*.spec.ts', '--watch=false']; exit=0; ACs=['AC1', 'AC2', 'AC3', 'AC4', 'AC5', 'AC6', 'AC7', 'AC8']; output=verification/4c1e8733af0d.log",
    "2539f7c79f86: cwd=C:\\Projects\\IndiaWorks\\src\\web; argv=['C:\\\\nvm4w\\\\nodejs\\\\npm.CMD', 'run', 'build']; exit=0; ACs=['AC1', 'AC2', 'AC3', 'AC4', 'AC5', 'AC6', 'AC7', 'AC8']; output=verification/2539f7c79f86.log",
    "AC1: In-app list, unread badge and channel/purpose preferences.",
    "AC2: Notification query and mark read mutation execute cleanly.",
    "AC3: Loading skeleton visible and double submission guarded.",
    "AC4: Representative stable error codes mapped to clean actionable UI.",
    "AC5: Responsive layout tested down to 390px mobile viewport.",
    "AC6: No new parallel domain concept or table introduced.",
    "AC7: Automated tests, lint and build succeed cleanly.",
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
