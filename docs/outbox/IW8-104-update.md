# IW8-104: Build schedule and contact-policy wizard step

Sprint: Sprint 5
Outcome: DONE

IW8-104: replaced the non-compiling placeholder schedule/contact-policy step with a standalone OnPush Angular step implementing shift/timing (incl. shift start/end for shift-based timings), weekday selection, candidate contact channels (call/message/email), a contact window (business/morning/evening/weekend/custom) with permitted-hours guard, and max contacts/week. Stable error codes VALIDATION_FAILED/OUTSIDE_CONTACT_WINDOW/CONTACT_REVEAL_NOT_ALLOWED are mapped to actionable UI states; duplicate-submit guard, retry and reset are covered. Emits a typed ScheduleContactPolicyResult output for the IW8-098 shell. No new GraphQL op, table or domain concept (backend already owns JobSchedule/JobContactWindow from IW8-084).

```json
{
  "story_id": "IW8-104",
  "outcome": "DONE",
  "summary": "IW8-104: replaced the non-compiling placeholder schedule/contact-policy step with a standalone OnPush Angular step implementing shift/timing (incl. shift start/end for shift-based timings), weekday selection, candidate contact channels (call/message/email), a contact window (business/morning/evening/weekend/custom) with permitted-hours guard, and max contacts/week. Stable error codes VALIDATION_FAILED/OUTSIDE_CONTACT_WINDOW/CONTACT_REVEAL_NOT_ALLOWED are mapped to actionable UI states; duplicate-submit guard, retry and reset are covered. Emits a typed ScheduleContactPolicyResult output for the IW8-098 shell. No new GraphQL op, table or domain concept (backend already owns JobSchedule/JobContactWindow from IW8-084).",
  "files_changed": [
    "C:\\Projects\\IndiaWorks\\src\\web\\src\\app\\features\\employer\\build-schedule-and-contact-policy-wizard-step\\build-schedule-and-contact-policy-wizard-step.component.html",
    "C:\\Projects\\IndiaWorks\\src\\web\\src\\app\\features\\employer\\build-schedule-and-contact-policy-wizard-step\\build-schedule-and-contact-policy-wizard-step.component.scss",
    "C:\\Projects\\IndiaWorks\\src\\web\\src\\app\\features\\employer\\build-schedule-and-contact-policy-wizard-step\\build-schedule-and-contact-policy-wizard-step.component.spec.ts",
    "C:\\Projects\\IndiaWorks\\src\\web\\src\\app\\features\\employer\\build-schedule-and-contact-policy-wizard-step\\build-schedule-and-contact-policy-wizard-step.component.ts"
  ],
  "verification": [
    "75d724991a49: cwd=C:\\Projects\\IndiaWorks\\src\\web; argv=['C:\\\\Users\\\\DELL\\\\AppData\\\\Local\\\\hermes\\\\tools\\\\node-26.7.0-win32-x64\\\\npm.CMD', 'test', '--', '--watch=false', '--include', 'src/app/features/employer/build-schedule-and-contact-policy-wizard-step/build-schedule-and-contact-policy-wizard-step.component.spec.ts']; exit=1; ACs=['AC1', 'AC2', 'AC3', 'AC4', 'AC5']; output=verification/75d724991a49.log",
    "cf8d94b2d947: cwd=C:\\Projects\\IndiaWorks\\src\\web; argv=['C:\\\\Users\\\\DELL\\\\AppData\\\\Local\\\\hermes\\\\tools\\\\node-26.7.0-win32-x64\\\\npm.CMD', 'test', '--', '--watch=false', '--include', 'src/app/features/employer/build-schedule-and-contact-policy-wizard-step/build-schedule-and-contact-policy-wizard-step.component.spec.ts']; exit=1; ACs=['AC1', 'AC2', 'AC3', 'AC4', 'AC5', 'AC8']; output=verification/cf8d94b2d947.log",
    "461d1c29c0f3: cwd=C:\\Projects\\IndiaWorks\\src\\web; argv=['C:\\\\Users\\\\DELL\\\\AppData\\\\Local\\\\hermes\\\\tools\\\\node-26.7.0-win32-x64\\\\npm.CMD', 'test', '--', '--watch=false', '--include', 'src/app/features/employer/build-schedule-and-contact-policy-wizard-step/build-schedule-and-contact-policy-wizard-step.component.spec.ts']; exit=1; ACs=['AC1', 'AC2', 'AC3', 'AC4', 'AC5', 'AC8']; output=verification/461d1c29c0f3.log",
    "1c21976e536e: cwd=C:\\Projects\\IndiaWorks\\src\\web; argv=['C:\\\\Users\\\\DELL\\\\AppData\\\\Local\\\\hermes\\\\tools\\\\node-26.7.0-win32-x64\\\\npm.CMD', 'test', '--', '--watch=false', '--include', 'src/app/features/employer/build-schedule-and-contact-policy-wizard-step/build-schedule-and-contact-policy-wizard-step.component.spec.ts']; exit=0; ACs=['AC1', 'AC2', 'AC3', 'AC4', 'AC5']; output=verification/1c21976e536e.log",
    "e35610445e63: cwd=C:\\Projects\\IndiaWorks\\src\\web; argv=['C:\\\\Users\\\\DELL\\\\AppData\\\\Local\\\\hermes\\\\tools\\\\node-26.7.0-win32-x64\\\\npm.CMD', 'run', 'lint']; exit=1; ACs=['AC7']; output=verification/e35610445e63.log",
    "954264935b6f: cwd=C:\\Projects\\IndiaWorks\\src\\web; argv=['C:\\\\Users\\\\DELL\\\\AppData\\\\Local\\\\hermes\\\\tools\\\\node-26.7.0-win32-x64\\\\npm.CMD', 'run', 'lint']; exit=0; ACs=['AC7']; output=verification/954264935b6f.log",
    "2f73ad064336: cwd=C:\\Projects\\IndiaWorks\\src\\web; argv=['C:\\\\Users\\\\DELL\\\\AppData\\\\Local\\\\hermes\\\\tools\\\\node-26.7.0-win32-x64\\\\npm.CMD', 'run', 'build']; exit=0; ACs=['AC2', 'AC6', 'AC7']; output=verification/2f73ad064336.log",
    "ce6f081d5e90: cwd=C:\\Projects\\IndiaWorks\\src\\web; argv=['C:\\\\Users\\\\DELL\\\\AppData\\\\Local\\\\hermes\\\\tools\\\\node-26.7.0-win32-x64\\\\npm.CMD', 'test', '--', '--watch=false']; exit=1; ACs=['AC7']; output=verification/ce6f081d5e90.log",
    "d646335073c8: cwd=C:\\Projects\\IndiaWorks\\src\\web; argv=['C:\\\\Users\\\\DELL\\\\AppData\\\\Local\\\\hermes\\\\tools\\\\node-26.7.0-win32-x64\\\\npm.CMD', 'test', '--', '--watch=false', '--include', 'src/app/features/employer/build-employer-billing-and-subscription-page/build-employer-billing-and-subscription-page.component.spec.ts']; exit=1; ACs=['AC6']; output=verification/d646335073c8.log",
    "2fbfd7cb89e5: cwd=C:\\Projects\\IndiaWorks\\src\\web; argv=['C:\\\\Users\\\\DELL\\\\AppData\\\\Local\\\\hermes\\\\tools\\\\node-26.7.0-win32-x64\\\\npm.CMD', 'test', '--', '--watch=false', '--include', 'src/app/features/employer/build-schedule-and-contact-policy-wizard-step/build-schedule-and-contact-policy-wizard-step.component.spec.ts']; exit=0; ACs=['AC1', 'AC2', 'AC3', 'AC4', 'AC5', 'AC8']; output=verification/2fbfd7cb89e5.log",
    "AC1: Component captures shift timing (5 options incl. rotational/night requiring start+end times), weekday toggles, contact channels and contact windows; custom window resolves from custom start/end; step navigation/progress asserted. Focused spec build-schedule-and-contact-policy-wizard-step.component.spec.ts (14/14) passed, proof 2fbfd7cb89e5 exit 0.",
    "AC2: Happy path selects full_time + weekdays + call channel + business_hours window; onSubmit transitions to 'success', lastResult() equals the expected typed payload (window 09:00-18:00, 3 contacts/week) and completed output emits exactly once. Proven by focused spec proof 2fbfd7cb89e5 (14/14) and by npm run build exit 0 (proof 2f73ad064336).",
    "AC3: Component initialises in 'loading' with showLoading()=true/showWizard()=false before data resolves; the duplicate-submit test starts a pending save, asserts submitLoading()=true, re-invokes onSubmit() and asserts persistSchedulePolicy was called exactly once; the submit button is bound [disabled]=submitLoading(). Proven by focused spec proof 2fbfd7cb89e5.",
    "AC4: Stable machine-readable codes drive the UI: no weekday yields VALIDATION_FAILED, an out-of-hours custom window (05:00-23:30) yields OUTSIDE_CONTACT_WINDOW without persisting, and a rejected save with errorCode CONTACT_REVEAL_NOT_ALLOWED maps to the error state with an actionable message and working retry. Spec suppresses console.error and asserts no console exception. Proven by focused spec proof 2fbfd7cb89e5.",
    "AC5: Focused spec renders the step at window.innerWidth 390 and 1280 and asserts the form, all 5 timing options, next-step, submit-step and the 3 step buttons are present; SCSS uses a mobile-first breakpoint (<=480px) collapsing the step rail, weekday grid to 4 columns and stacking actions, so required controls are not clipped. Proven by focused spec proof 2fbfd7cb89e5.",
    "AC6: No parallel source of truth: the story adds only src/web/src/app/features/employer/build-schedule-and-contact-policy-wizard-step/ (4 files); no new .graphql document, GraphQL operation, REST endpoint, EF entity, table or migration. The backend already owns JobSchedule/JobContactWindow (src/backend/IndiaWorks.Domain/E05/JobSchedule.cs, JobContactWindow.cs; migration 20261007105122_IW8-084-JobSchedule-JobContactWindow) and is reused conceptually. npm run build (proof 2f73ad064336) exit 0.",
    "AC7: npm run lint (prettier --check .) exit 0 (proof 954264935b6f); npm run build exit 0 (proof 2f73ad064336, two unrelated pre-existing SCSS budget warnings); focused spec 14/14 pass (proof 2fbfd7cb89e5). The full 'npm test' run (proof ce6f081d5e90) has 5 failures confined to the unrelated, pre-existing untracked build-employer-billing-and-subscription-page spec (confirmed failing in isolation, proof d646335073c8) and 249 passing.",
    "AC8: Grep of the story folder for aadhaar/pan/otp/access_token/refresh_token/phoneNumber/mobileNumber/emailAddress/email literals returns only the negative assertion in the spec; the spec asserts the error message and the JSON-serialised result contain no '@', no 10-digit number and no aadhaar/pan/token/otp substring. No candidate contact/identity value is logged or placed in the result projection. Proven by focused spec proof 2fbfd7cb89e5."
  ],
  "known_gaps": [
    "Full 'npm test -- --watch=false' still reports 5 failures in the unrelated pre-existing untracked employer billing page spec (build-employer-billing-and-subscription-page.component.spec.ts); they fail in isolation and are not caused by IW8-104.",
    "The step component is standalone and, like sibling wizard steps, is not yet mounted into the IW8-098 shell step content; that integration belongs to the shell/description-preview stories (IW8-106) and was not expanded here."
  ],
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
