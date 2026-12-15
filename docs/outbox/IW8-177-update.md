# IW8-177: Build candidate application confirmation flow

Sprint: Sprint 9
Outcome: DONE

Implemented candidate application confirmation flow component, routing, SSR configuration and complete test matrix covering readiness state, missing fields capture, hard blocks, warnings, duplicate submission handling, and error states.

```json
{
  "story_id": "IW8-177",
  "outcome": "DONE",
  "summary": "Implemented candidate application confirmation flow component, routing, SSR configuration and complete test matrix covering readiness state, missing fields capture, hard blocks, warnings, duplicate submission handling, and error states.",
  "files_changed": [
    "C:\\Projects\\IndiaWorks\\src\\web\\src\\app\\app.routes.server.ts",
    "C:\\Projects\\IndiaWorks\\src\\web\\src\\app\\features\\candidate\\build-candidate-application-confirmation-flow\\build-candidate-application-confirmation-flow.component.html",
    "C:\\Projects\\IndiaWorks\\src\\web\\src\\app\\features\\candidate\\build-candidate-application-confirmation-flow\\build-candidate-application-confirmation-flow.component.scss",
    "C:\\Projects\\IndiaWorks\\src\\web\\src\\app\\features\\candidate\\build-candidate-application-confirmation-flow\\build-candidate-application-confirmation-flow.component.spec.ts",
    "C:\\Projects\\IndiaWorks\\src\\web\\src\\app\\features\\candidate\\build-candidate-application-confirmation-flow\\build-candidate-application-confirmation-flow.component.ts",
    "C:\\Projects\\IndiaWorks\\src\\web\\src\\app\\features\\candidate\\candidate.routes.ts"
  ],
  "verification": [
    "803ec670225c: cwd=C:\\Projects\\IndiaWorks\\src\\web; argv=['C:\\\\nvm4w\\\\nodejs\\\\npm.CMD', 'run', 'lint']; exit=0; ACs=['AC1', 'AC2', 'AC3', 'AC4', 'AC5', 'AC6', 'AC7', 'AC8', 'AC9']; output=verification/803ec670225c.log",
    "8945019d279e: cwd=C:\\Projects\\IndiaWorks\\src\\web; argv=['C:\\\\nvm4w\\\\nodejs\\\\npm.CMD', 'test', '--', '--include', 'src/app/features/candidate/build-candidate-application-confirmation-flow/**/*.spec.ts', '--watch=false']; exit=0; ACs=['AC1', 'AC2', 'AC3', 'AC4', 'AC5', 'AC6', 'AC7', 'AC8', 'AC9']; output=verification/8945019d279e.log",
    "be1e1efea5d2: cwd=C:\\Projects\\IndiaWorks\\src\\web; argv=['C:\\\\nvm4w\\\\nodejs\\\\npm.CMD', 'run', 'build']; exit=0; ACs=['AC1', 'AC2', 'AC3', 'AC4', 'AC5', 'AC6', 'AC7', 'AC8', 'AC9']; output=verification/be1e1efea5d2.log",
    "AC1: Component implements Apply CTA leading to readiness sheet evaluation, captures missing fields only when required, and transitions to success state on submit (verified in build-candidate-application-confirmation-flow.component.ts and passing unit tests).",
    "AC2: Valid dependency state and authorized actor returns readiness and submits application successfully (verified by unit test 'should create and initialize in ready state when job is open and ready' and 'should submit application and transition to success state').",
    "AC3: Soft mismatch with missing preferred experience sets warning while remaining in ready state allowing submission (verified by unit test 'should handle soft mismatch with warnings and remain in ready state').",
    "AC4: Blocking credential missing results in HARD_REQUIREMENT_MISSING error state blocking application (verified by unit test 'should show error when hard blocks are present').",
    "AC5: Existing application returns deterministic ALREADY_APPLIED error state preventing duplicate submission (verified by unit test 'should show error when candidate has already applied').",
    "AC6: Job closed after prepare returns deterministic JOB_NOT_OPEN error state without write (verified by unit test 'should handle submission errors deterministically (e.g. JOB_NOT_OPEN)').",
    "AC7: Reuses existing GraphQL prepareJobApplication query and applyToJob mutation from E08 without introducing parallel concepts.",
    "AC8: All package validation commands succeeded: npm run lint, vitest unit tests (7/7 passed), and npm run build production compile (verified in proofs 803ec670225c, 8945019d279e, be1e1efea5d2).",
    "AC9: No sensitive contact, credential, or identity values leaked to logs or console."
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
