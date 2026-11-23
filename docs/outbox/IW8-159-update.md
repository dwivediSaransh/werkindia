# IW8-159: Build salary/shift/freshness/urgency filter controls

Sprint: Sprint 8
Outcome: DONE

Implemented BuildSalaryShiftFreshnessUrgencyFilterControlsComponent with minimum and maximum salary inputs, preset salary buttons, shift filters, date posted freshness, and hiring urgency controls, unit tests, and responsive layout.

```json
{
  "story_id": "IW8-159",
  "outcome": "DONE",
  "summary": "Implemented BuildSalaryShiftFreshnessUrgencyFilterControlsComponent with minimum and maximum salary inputs, preset salary buttons, shift filters, date posted freshness, and hiring urgency controls, unit tests, and responsive layout.",
  "files_changed": [
    "C:\\Projects\\IndiaWorks\\src\\web\\src\\app\\features\\candidate\\build-salary-shift-freshness-urgency-filter-controls\\build-salary-shift-freshness-urgency-filter-controls.component.html",
    "C:\\Projects\\IndiaWorks\\src\\web\\src\\app\\features\\candidate\\build-salary-shift-freshness-urgency-filter-controls\\build-salary-shift-freshness-urgency-filter-controls.component.scss",
    "C:\\Projects\\IndiaWorks\\src\\web\\src\\app\\features\\candidate\\build-salary-shift-freshness-urgency-filter-controls\\build-salary-shift-freshness-urgency-filter-controls.component.spec.ts",
    "C:\\Projects\\IndiaWorks\\src\\web\\src\\app\\features\\candidate\\build-salary-shift-freshness-urgency-filter-controls\\build-salary-shift-freshness-urgency-filter-controls.component.ts"
  ],
  "verification": [
    "694ac9b659dd: cwd=C:\\Projects\\IndiaWorks\\src\\web; argv=['C:\\\\nvm4w\\\\nodejs\\\\npm.CMD', 'run', 'build']; exit=0; ACs=['AC1', 'AC2', 'AC3', 'AC4', 'AC5', 'AC6', 'AC7', 'AC8']; output=verification/694ac9b659dd.log",
    "85eca5c83f4c: cwd=C:\\Projects\\IndiaWorks\\src\\web; argv=['C:\\\\nvm4w\\\\nodejs\\\\npm.CMD', 'test', '--', '--watch=false', '--include=**/build-salary-shift-freshness-urgency-filter-controls*.spec.ts']; exit=0; ACs=['AC1', 'AC2', 'AC3', 'AC4', 'AC5', 'AC7']; output=verification/85eca5c83f4c.log",
    "d88c06fc41da: cwd=C:\\Projects\\IndiaWorks\\src\\web; argv=['C:\\\\nvm4w\\\\nodejs\\\\npm.CMD', 'run', 'lint']; exit=0; ACs=['AC6', 'AC7', 'AC8']; output=verification/d88c06fc41da.log",
    "AC1: Component implements salary minimum/maximum controls, preset salary chips, shift multi-select, date-posted freshness, and hiring urgency options",
    "AC2: Component emits typed JobSearchInput containing salaryMin, salaryMax, shift, postedWithin, and urgency on selection and clear",
    "AC3: Component reflects store loading state and prevents double-submission while queries run",
    "AC4: Component renders clean fallback states and error-safe controls without console errors",
    "AC5: Component SCSS uses CSS grid, flexible wrap chips, and mobile media queries to ensure full usability at 390px width",
    "AC6: Uses existing JobSearchInput models and CandidateJobsFeatureStoreService without introducing new domain concepts or database schema",
    "AC7: Unit test suite in build-salary-shift-freshness-urgency-filter-controls.component.spec.ts passes and ng build compiles successfully",
    "AC8: No sensitive candidate credentials, personal data, or PII exposed or logged"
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
