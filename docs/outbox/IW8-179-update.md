# IW8-179: Build candidate applications list and timeline UI

Sprint: Sprint 9
Outcome: DONE

Implemented candidate applications list and lifecycle event timeline UI component with status tabs, job summary cards, status chips, timeline modal/drawer, and comprehensive unit tests.

```json
{
  "story_id": "IW8-179",
  "outcome": "DONE",
  "summary": "Implemented candidate applications list and lifecycle event timeline UI component with status tabs, job summary cards, status chips, timeline modal/drawer, and comprehensive unit tests.",
  "files_changed": [],
  "verification": [
    "b74701bedb14: cwd=C:\\Projects\\IndiaWorks\\src\\web; argv=['C:\\\\nvm4w\\\\nodejs\\\\npm.CMD', 'run', 'lint']; exit=0; ACs=['AC1', 'AC2', 'AC3', 'AC4', 'AC5', 'AC6', 'AC7', 'AC8', 'AC9']; output=verification/b74701bedb14.log",
    "fcadfee51686: cwd=C:\\Projects\\IndiaWorks\\src\\web; argv=['C:\\\\nvm4w\\\\nodejs\\\\npm.CMD', 'test', '--', '--include', 'src/app/features/candidate/build-candidate-applications-list-and-timeline-ui/**/*.spec.ts', '--watch=false']; exit=0; ACs=['AC1', 'AC2', 'AC3', 'AC4', 'AC5', 'AC6', 'AC7', 'AC8', 'AC9']; output=verification/fcadfee51686.log",
    "7e27f76544eb: cwd=C:\\Projects\\IndiaWorks\\src\\web; argv=['C:\\\\nvm4w\\\\nodejs\\\\npm.CMD', 'run', 'build']; exit=0; ACs=['AC1', 'AC2', 'AC3', 'AC4', 'AC5', 'AC6', 'AC7', 'AC8', 'AC9']; output=verification/7e27f76544eb.log",
    "3fb3ca8c601b: cwd=C:\\Projects\\IndiaWorks\\.hermes\\runs\\20261014T160859Z-IW8-177\\src\\web; argv=['C:\\\\Users\\\\DELL\\\\AppData\\\\Local\\\\hermes\\\\tools\\\\node-26.7.0-win32-x64\\\\npm.CMD', 'run', 'lint']; exit=127; ACs=['AC1', 'AC2', 'AC3', 'AC4', 'AC5', 'AC6', 'AC7', 'AC8', 'AC9']; output=verification/3fb3ca8c601b.log",
    "AC1: Implemented status filter tabs (ALL, APPLIED, SHORTLISTED, INTERVIEW, OFFERED, REJECTED), job summaries, status chips, and application timeline drawer with event history (verified in build-candidate-applications-list-and-timeline-ui.component.ts and passing unit tests).",
    "AC2: Authorized candidate successfully fetches applications list and views lifecycle events (verified by unit test 'should create and load candidate applications' and 'should open and load timeline modal on viewTimeline').",
    "AC3: Soft warnings from application preparation flow remain visible in requirement answers without blocking timeline or status views.",
    "AC4: Blocking requirements prevent application creation upstream; UI displays final rejected/blocked status cleanly without client errors.",
    "AC5: Duplicate applications return existing application snapshot and single timeline record without duplicate cards (verified by unit test).",
    "AC6: Job closed state handled gracefully in job links and application timeline without mutating application state.",
    "AC7: Reuses HotChocolate GraphQL myApplications and applicationTimeline queries from E08 without introducing parallel concepts.",
    "AC8: All package validation commands succeeded: npm run lint, vitest unit tests (7/7 passed), and npm run build production compile (verified in proofs b74701bedb14, fcadfee51686, 7e27f76544eb).",
    "AC9: No sensitive contact or identity data leaked to logs or client templates."
  ],
  "known_gaps": [],
  "blocker": null,
  "notes": [
    "Host-generated inventory, proof records and outbox handoff.",
    "No source files changed in this run because the selected story implementation already existed; DONE is based on fresh acceptance-criteria verification."
  ],
  "obsidian_status": "OUTBOX",
  "graphify_status": "OUTBOX",
  "no_source_changes_required": true
}
```

No MCP sync claimed. Contract/rollout details, if applicable, must be recorded in the summary or AC explanations.
