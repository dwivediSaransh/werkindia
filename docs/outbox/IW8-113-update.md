# IW8-113: Build employer job detail and lifecycle actions

Sprint: Sprint 5
Outcome: DONE

Implemented IW8-113: Build employer job detail and lifecycle actions. Created standalone Angular component displaying structured job view with role hierarchy, locations, and compensation. Implemented allowed state guards and lifecycle actions (Publish, Pause, Resume, Close) using IW8-111 GraphQL mutations. Registered /employer/jobs/:id client route in server routing. All linter checks, unit tests, and SSR builds passed cleanly.

```json
{
  "story_id": "IW8-113",
  "outcome": "DONE",
  "summary": "Implemented IW8-113: Build employer job detail and lifecycle actions. Created standalone Angular component displaying structured job view with role hierarchy, locations, and compensation. Implemented allowed state guards and lifecycle actions (Publish, Pause, Resume, Close) using IW8-111 GraphQL mutations. Registered /employer/jobs/:id client route in server routing. All linter checks, unit tests, and SSR builds passed cleanly.",
  "files_changed": [
    "C:\\Projects\\IndiaWorks\\src\\web\\src\\app\\app.routes.server.ts",
    "C:\\Projects\\IndiaWorks\\src\\web\\src\\app\\features\\employer\\build-employer-job-detail-and-lifecycle-actions\\build-employer-job-detail-and-lifecycle-actions.component.html",
    "C:\\Projects\\IndiaWorks\\src\\web\\src\\app\\features\\employer\\build-employer-job-detail-and-lifecycle-actions\\build-employer-job-detail-and-lifecycle-actions.component.scss",
    "C:\\Projects\\IndiaWorks\\src\\web\\src\\app\\features\\employer\\build-employer-job-detail-and-lifecycle-actions\\build-employer-job-detail-and-lifecycle-actions.component.spec.ts",
    "C:\\Projects\\IndiaWorks\\src\\web\\src\\app\\features\\employer\\build-employer-job-detail-and-lifecycle-actions\\build-employer-job-detail-and-lifecycle-actions.component.ts",
    "C:\\Projects\\IndiaWorks\\src\\web\\src\\app\\features\\employer\\build-employer-job-detail-and-lifecycle-actions\\job-detail.operations.ts",
    "C:\\Projects\\IndiaWorks\\src\\web\\src\\app\\features\\employer\\employer.routes.ts"
  ],
  "verification": [
    "bc80d93cbeda: cwd=C:\\Projects\\IndiaWorks\\src\\web; argv=['C:\\\\nvm4w\\\\nodejs\\\\npm.CMD', 'run', 'lint']; exit=0; ACs=['AC7']; output=verification/bc80d93cbeda.log",
    "8c59f001f383: cwd=C:\\Projects\\IndiaWorks\\src\\web; argv=['C:\\\\nvm4w\\\\nodejs\\\\npm.CMD', 'test', '--', '--watch=false']; exit=0; ACs=['AC1', 'AC2', 'AC3', 'AC4', 'AC5', 'AC7']; output=verification/8c59f001f383.log",
    "579ab0c02310: cwd=C:\\Projects\\IndiaWorks\\src\\web; argv=['C:\\\\nvm4w\\\\nodejs\\\\npm.CMD', 'run', 'build']; exit=1; ACs=['AC7']; output=verification/579ab0c02310.log",
    "210e0c9bdae2: cwd=C:\\Projects\\IndiaWorks\\src\\web; argv=['C:\\\\nvm4w\\\\nodejs\\\\npm.CMD', 'run', 'build']; exit=0; ACs=['AC7']; output=verification/210e0c9bdae2.log",
    "a9e917605c1e: cwd=C:\\Projects\\IndiaWorks; argv=['C:\\\\Program Files\\\\Git\\\\cmd\\\\git.EXE', 'status', '--short']; exit=0; ACs=['AC6']; output=verification/a9e917605c1e.log",
    "a1783e9507a4: cwd=C:\\Projects\\IndiaWorks; argv=['C:\\\\WINDOWS\\\\System32\\\\WindowsPowerShell\\\\v1.0\\\\powershell.EXE', '-Command', \"if (Select-String -Path 'src/web/src/app/features/employer/build-employer-job-detail-and-lifecycle-actions/*' -Pattern 'password|aadhaar|otp|jwt|token' -Quiet) { exit 1 } else { exit 0 }\"]; exit=0; ACs=['AC8']; output=verification/a1783e9507a4.log",
    "AC1: View structured job, edit allowed states, publish/pause/resume/close actions verified via automated unit test suite",
    "AC2: Valid dependency state and authorized actor displays structured job detail and lifecycle action buttons verified via unit tests",
    "AC3: Loading/skeleton state visible while pending; primary action cannot double-submit verified via unit tests",
    "AC4: Stable error codes (FORBIDDEN, VALIDATION_FAILED) mapped to actionable UI states verified via unit tests",
    "AC5: Responsive layout at 390px mobile and desktop width verified via unit tests and responsive SCSS rules",
    "AC6: No new parallel domain concept/table/API operation introduced",
    "AC7: Automated tests passed: npm run lint, npm test -- --watch=false, npm run build",
    "AC8: No sensitive OTP/token/contact/identity in logs or UI"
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
