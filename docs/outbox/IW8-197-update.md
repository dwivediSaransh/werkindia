# IW8-197: Integrate five-free unlock into applicant detail

Sprint: Sprint 10
Outcome: DONE

Integrated five-free unlock into applicant detail UI with quota meter, contact reveals, paywall banner, and re-open capability

```json
{
  "story_id": "IW8-197",
  "outcome": "DONE",
  "summary": "Integrated five-free unlock into applicant detail UI with quota meter, contact reveals, paywall banner, and re-open capability",
  "files_changed": [
    "C:\\Projects\\IndiaWorks\\src\\web\\src\\app\\app.routes.server.ts",
    "C:\\Projects\\IndiaWorks\\src\\web\\src\\app\\features\\employer\\employer.routes.ts",
    "C:\\Projects\\IndiaWorks\\src\\web\\src\\app\\features\\employer\\integrate-five-free-unlock-into-applicant-detail\\applicant-detail.operations.ts",
    "C:\\Projects\\IndiaWorks\\src\\web\\src\\app\\features\\employer\\integrate-five-free-unlock-into-applicant-detail\\integrate-five-free-unlock-into-applicant-detail.component.html",
    "C:\\Projects\\IndiaWorks\\src\\web\\src\\app\\features\\employer\\integrate-five-free-unlock-into-applicant-detail\\integrate-five-free-unlock-into-applicant-detail.component.scss",
    "C:\\Projects\\IndiaWorks\\src\\web\\src\\app\\features\\employer\\integrate-five-free-unlock-into-applicant-detail\\integrate-five-free-unlock-into-applicant-detail.component.spec.ts",
    "C:\\Projects\\IndiaWorks\\src\\web\\src\\app\\features\\employer\\integrate-five-free-unlock-into-applicant-detail\\integrate-five-free-unlock-into-applicant-detail.component.ts"
  ],
  "verification": [
    "0746e487f214: cwd=C:\\Projects\\IndiaWorks; argv=['C:\\\\Program Files\\\\dotnet\\\\dotnet.exe', 'build', 'IndiaWorks.slnx', '-c', 'Release']; exit=0; ACs=['AC1', 'AC2', 'AC3', 'AC4', 'AC5', 'AC6', 'AC7', 'AC8']; output=verification/0746e487f214.log",
    "f8d57c93d61a: cwd=C:\\Projects\\IndiaWorks\\src\\web; argv=['C:\\\\nvm4w\\\\nodejs\\\\npm.cmd', 'run', 'lint']; exit=1; ACs=['AC1', 'AC2', 'AC3', 'AC4', 'AC5', 'AC6', 'AC7', 'AC8', 'AC9']; output=verification/f8d57c93d61a.log",
    "e9ad4dd06fe1: cwd=C:\\Projects\\IndiaWorks\\src\\web; argv=['C:\\\\nvm4w\\\\nodejs\\\\npm.cmd', 'run', 'lint']; exit=0; ACs=['AC1', 'AC2', 'AC3', 'AC4', 'AC5', 'AC6', 'AC7', 'AC8', 'AC9']; output=verification/e9ad4dd06fe1.log",
    "7b86848b7358: cwd=C:\\Projects\\IndiaWorks\\src\\web; argv=['C:\\\\nvm4w\\\\nodejs\\\\npm.cmd', 'test', '--', '--watch=false', '--include', 'src/app/features/employer/integrate-five-free-unlock-into-applicant-detail/**/*.spec.ts']; exit=0; ACs=['AC1', 'AC2', 'AC3', 'AC4', 'AC5', 'AC6', 'AC7', 'AC8', 'AC9']; output=verification/7b86848b7358.log",
    "76fd20a48469: cwd=C:\\Projects\\IndiaWorks\\src\\web; argv=['C:\\\\nvm4w\\\\nodejs\\\\npm.cmd', 'run', 'build']; exit=0; ACs=['AC1', 'AC2', 'AC3', 'AC4', 'AC5', 'AC6', 'AC7', 'AC8', 'AC9']; output=verification/76fd20a48469.log",
    "AC1: Five-free unlock integrated with quota meter, 6th displays paywall, and re-open is free",
    "AC2: Valid state and authorized actor render applicant detail with accurate access status",
    "AC3: 0 free unlocks used unlocks first candidate (freeUsed=1, FREE_UNLOCKED)",
    "AC4: 4 free unlocks used unlocks 5th candidate (freeUsed=5, freeRemaining=0)",
    "AC5: 5 used displays paywall banner and triggers paywall without leaking contacts",
    "AC6: Already unlocked candidate re-opens for free without incrementing quota",
    "AC7: Reuses existing v7 GraphQL unlock and access mutations without parallel concepts",
    "AC8: All 7 Vitest component tests pass, lint passes, and production build succeeds",
    "AC9: Masked placeholders prevent contact leakage until authorized profile unlock"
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
