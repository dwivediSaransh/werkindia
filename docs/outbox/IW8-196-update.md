# IW8-196: Build employer applicants list with masked cards

Sprint: Sprint 10
Outcome: DONE

Built employer applicants list with masked cards, status and stage filters, commercial access badge, unlock CTA with paywall modal redirection, and responsive mobile layout

```json
{
  "story_id": "IW8-196",
  "outcome": "DONE",
  "summary": "Built employer applicants list with masked cards, status and stage filters, commercial access badge, unlock CTA with paywall modal redirection, and responsive mobile layout",
  "files_changed": [
    "C:\\Projects\\IndiaWorks\\src\\web\\src\\app\\app.routes.server.ts",
    "C:\\Projects\\IndiaWorks\\src\\web\\src\\app\\features\\employer\\build-employer-applicants-list-with-masked-cards\\applicants-list.operations.ts",
    "C:\\Projects\\IndiaWorks\\src\\web\\src\\app\\features\\employer\\build-employer-applicants-list-with-masked-cards\\build-employer-applicants-list-with-masked-cards.component.html",
    "C:\\Projects\\IndiaWorks\\src\\web\\src\\app\\features\\employer\\build-employer-applicants-list-with-masked-cards\\build-employer-applicants-list-with-masked-cards.component.scss",
    "C:\\Projects\\IndiaWorks\\src\\web\\src\\app\\features\\employer\\build-employer-applicants-list-with-masked-cards\\build-employer-applicants-list-with-masked-cards.component.spec.ts",
    "C:\\Projects\\IndiaWorks\\src\\web\\src\\app\\features\\employer\\build-employer-applicants-list-with-masked-cards\\build-employer-applicants-list-with-masked-cards.component.ts",
    "C:\\Projects\\IndiaWorks\\src\\web\\src\\app\\features\\employer\\employer.routes.ts"
  ],
  "verification": [
    "cf0e1cfc183b: cwd=C:\\Projects\\IndiaWorks; argv=['C:\\\\Program Files\\\\dotnet\\\\dotnet.exe', 'build', 'IndiaWorks.slnx', '-c', 'Release']; exit=0; ACs=['AC1', 'AC2', 'AC3', 'AC4', 'AC5']; output=verification/cf0e1cfc183b.log",
    "5ad1e37f5480: cwd=C:\\Projects\\IndiaWorks\\src\\web; argv=['C:\\\\nvm4w\\\\nodejs\\\\npm.cmd', 'run', 'lint']; exit=0; ACs=['AC1', 'AC2', 'AC3', 'AC4', 'AC5', 'AC6', 'AC7', 'AC8']; output=verification/5ad1e37f5480.log",
    "dbda70fb1f60: cwd=C:\\Projects\\IndiaWorks\\src\\web; argv=['C:\\\\nvm4w\\\\nodejs\\\\npm.cmd', 'test', '--', '--watch=false', '--include', 'src/app/features/employer/build-employer-applicants-list-with-masked-cards/**/*.spec.ts']; exit=1; ACs=['AC1', 'AC2', 'AC3', 'AC4', 'AC5', 'AC6', 'AC7', 'AC8']; output=verification/dbda70fb1f60.log",
    "17540dda516c: cwd=C:\\Projects\\IndiaWorks\\src\\web; argv=['C:\\\\nvm4w\\\\nodejs\\\\npm.cmd', 'test', '--', '--watch=false', '--include', 'src/app/features/employer/build-employer-applicants-list-with-masked-cards/**/*.spec.ts']; exit=1; ACs=['AC1', 'AC2', 'AC3', 'AC4', 'AC5', 'AC6', 'AC7', 'AC8']; output=verification/17540dda516c.log",
    "c2c2cdb343b2: cwd=C:\\Projects\\IndiaWorks\\src\\web; argv=['C:\\\\nvm4w\\\\nodejs\\\\npm.cmd', 'test', '--', '--watch=false', '--include', 'src/app/features/employer/build-employer-applicants-list-with-masked-cards/**/*.spec.ts']; exit=0; ACs=['AC1', 'AC2', 'AC3', 'AC4', 'AC5', 'AC6', 'AC7', 'AC8']; output=verification/c2c2cdb343b2.log",
    "36542dcfb26f: cwd=C:\\Projects\\IndiaWorks\\src\\web; argv=['C:\\\\nvm4w\\\\nodejs\\\\npm.cmd', 'run', 'build']; exit=1; ACs=['AC1', 'AC2', 'AC3', 'AC4', 'AC5', 'AC6', 'AC7', 'AC8']; output=verification/36542dcfb26f.log",
    "5578a41f4bb2: cwd=C:\\Projects\\IndiaWorks\\src\\web; argv=['C:\\\\nvm4w\\\\nodejs\\\\npm.cmd', 'run', 'build']; exit=0; ACs=['AC1', 'AC2', 'AC3', 'AC4', 'AC5', 'AC6', 'AC7', 'AC8']; output=verification/5578a41f4bb2.log",
    "AC1: Applicant count, masked candidate cards, status/stage filters, free unlock badge, and unlock CTA implemented and verified",
    "AC2: Valid state and authorized employer actor render job applicants list with edges, page info, and access state",
    "AC3: Skeleton placeholders display while query is pending and action buttons prevent double submission",
    "AC4: Stable error codes (FORBIDDEN, JOB_NOT_FOUND, VALIDATION_FAILED) mapped to actionable UI alert states with retry",
    "AC5: Responsive design verified down to 390px mobile viewports without clipped controls",
    "AC6: Implemented using existing v7 GraphQL connection and contracts without parallel domain concepts",
    "AC7: Component unit tests pass, Prettier lint check passes, and Angular production build succeeds",
    "AC8: Un-unlocked candidate phone and email values are strictly masked in both UI view and query projections"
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
