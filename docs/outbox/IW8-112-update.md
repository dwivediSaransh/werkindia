# IW8-112: Build employer job list and status filters

Sprint: Sprint 5
Outcome: DONE

Implemented IW8-112: Build employer job list and status filters. Added standalone Angular component with Signal-based state management, responsive filters for draft/published/paused/closed states, vacancy count, applicant count placeholder, and plan/promotion indicators. All automated linters, specs, and builds passed cleanly.

```json
{
  "story_id": "IW8-112",
  "outcome": "DONE",
  "summary": "Implemented IW8-112: Build employer job list and status filters. Added standalone Angular component with Signal-based state management, responsive filters for draft/published/paused/closed states, vacancy count, applicant count placeholder, and plan/promotion indicators. All automated linters, specs, and builds passed cleanly.",
  "files_changed": [
    "C:\\Projects\\IndiaWorks\\src\\web\\src\\app\\features\\employer\\build-employer-job-list-and-status-filters\\build-employer-job-list-and-status-filters.component.html",
    "C:\\Projects\\IndiaWorks\\src\\web\\src\\app\\features\\employer\\build-employer-job-list-and-status-filters\\build-employer-job-list-and-status-filters.component.scss",
    "C:\\Projects\\IndiaWorks\\src\\web\\src\\app\\features\\employer\\build-employer-job-list-and-status-filters\\build-employer-job-list-and-status-filters.component.spec.ts",
    "C:\\Projects\\IndiaWorks\\src\\web\\src\\app\\features\\employer\\build-employer-job-list-and-status-filters\\build-employer-job-list-and-status-filters.component.ts",
    "C:\\Projects\\IndiaWorks\\src\\web\\src\\app\\features\\employer\\build-employer-job-list-and-status-filters\\job-list.operations.ts",
    "C:\\Projects\\IndiaWorks\\src\\web\\src\\app\\features\\employer\\employer.routes.ts"
  ],
  "verification": [
    "c63e075f1dbb: cwd=C:\\Projects\\IndiaWorks\\src\\web; argv=['C:\\\\nvm4w\\\\nodejs\\\\npm.CMD', 'run', 'lint']; exit=0; ACs=['AC7']; output=verification/c63e075f1dbb.log",
    "87d74ff38c5b: cwd=C:\\Projects\\IndiaWorks\\src\\web; argv=['C:\\\\nvm4w\\\\nodejs\\\\npm.CMD', 'test', '--', '--watch=false']; exit=0; ACs=['AC1', 'AC2', 'AC3', 'AC4', 'AC5', 'AC7']; output=verification/87d74ff38c5b.log",
    "78e705900d46: cwd=C:\\Projects\\IndiaWorks\\src\\web; argv=['C:\\\\nvm4w\\\\nodejs\\\\npm.CMD', 'run', 'build']; exit=0; ACs=['AC7']; output=verification/78e705900d46.log",
    "d9b02b182315: cwd=C:\\Projects\\IndiaWorks; argv=['C:\\\\Program Files\\\\Git\\\\cmd\\\\git.EXE', 'status', '--short']; exit=0; ACs=['AC6']; output=verification/d9b02b182315.log",
    "937f4fbe1dd7: cwd=C:\\Projects\\IndiaWorks; argv=['C:\\\\Program Files\\\\Git\\\\cmd\\\\git.EXE', 'grep', '-i', '-E', '(password|aadhaar|otp|jwt|token)', 'src/web/src/app/features/employer/build-employer-job-list-and-status-filters']; exit=1; ACs=['AC8']; output=verification/937f4fbe1dd7.log",
    "7d4cd33fcf98: cwd=C:\\Projects\\IndiaWorks; argv=['C:\\\\WINDOWS\\\\System32\\\\WindowsPowerShell\\\\v1.0\\\\powershell.EXE', '-Command', \"if (Select-String -Path 'src/web/src/app/features/employer/build-employer-job-list-and-status-filters/*' -Pattern 'password|aadhaar|otp|jwt|token' -Quiet) { exit 1 } else { exit 0 }\"]; exit=0; ACs=['AC8']; output=verification/7d4cd33fcf98.log",
    "AC1: List drafts/published/paused/closed with vacancies, application count placeholder and plan/promotion indicators verified via automated unit test suite",
    "AC2: Valid dependency state and authorized actor displays jobs and count pills verified via unit test suite",
    "AC3: Loading/skeleton state visible while pending; primary action cannot double-submit verified via unit test suite",
    "AC4: Stable error codes (FORBIDDEN, VALIDATION_FAILED) mapped to actionable UI states verified via unit test suite",
    "AC5: Responsive layout at 390px mobile and desktop width verified via unit test suite and responsive SCSS rules",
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
