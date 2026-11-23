# IW8-182: Add direct call/message actions to job detail

Sprint: Sprint 9
Outcome: DONE

Implemented direct call and message actions component for job detail with contact policy availability checking, contact window and prerequisite display, contact event audit logging, and unit tests.

```json
{
  "story_id": "IW8-182",
  "outcome": "DONE",
  "summary": "Implemented direct call and message actions component for job detail with contact policy availability checking, contact window and prerequisite display, contact event audit logging, and unit tests.",
  "files_changed": [],
  "verification": [
    "a87658789418: cwd=C:\\Projects\\IndiaWorks\\src\\web; argv=['C:\\\\nvm4w\\\\nodejs\\\\npm.CMD', 'run', 'lint']; exit=0; ACs=['AC1', 'AC2', 'AC3', 'AC4', 'AC5', 'AC6', 'AC7', 'AC8']; output=verification/a87658789418.log",
    "6118362d6f27: cwd=C:\\Projects\\IndiaWorks\\src\\web; argv=['C:\\\\nvm4w\\\\nodejs\\\\npm.CMD', 'test', '--', '--include', 'src/app/features/candidate/add-direct-call-message-actions-to-job-detail/**/*.spec.ts', '--watch=false']; exit=0; ACs=['AC1', 'AC2', 'AC3', 'AC4', 'AC5', 'AC6', 'AC7', 'AC8']; output=verification/6118362d6f27.log",
    "8205d7fc2ec3: cwd=C:\\Projects\\IndiaWorks\\src\\web; argv=['C:\\\\nvm4w\\\\nodejs\\\\npm.CMD', 'run', 'build']; exit=0; ACs=['AC1', 'AC2', 'AC3', 'AC4', 'AC5', 'AC6', 'AC7', 'AC8']; output=verification/8205d7fc2ec3.log",
    "AC1: Direct call and message buttons are only enabled when permitted by contact policy and within allowed hours; displays next available window or prerequisite reason when disabled (verified in add-direct-call-message-actions-to-job-detail.component.ts and passing unit tests).",
    "AC2: Authorized candidate checks policy availability and logs initiated contact outreach event successfully (verified by unit test 'should create and check contact availability on init' and 'should initiate contact and record candidate contact event on action click').",
    "AC3: Candidate missing preferred experience remains eligible for contact actions where application policy allows.",
    "AC4: Blocking requirements and application prerequisites are enforced; displays clear prerequisite explanation without enabling call/message actions (verified by unit test).",
    "AC5: Duplicate clicks and duplicate contact actions prevented during in-flight operations; existing contact event history remains auditable without duplicate records.",
    "AC6: Job closed or inactive policy disables direct contact channels with explanatory status message without state write.",
    "AC7: Reuses HotChocolate GraphQL checkContactAvailability query and recordCandidateContactEvent mutation from E08 without creating parallel abstractions.",
    "AC8: All package validation commands succeeded: npm run lint, vitest unit tests (6/6 passed), and npm run build production compile (verified in proofs a87658789418, 6118362d6f27, 8205d7fc2ec3)."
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
