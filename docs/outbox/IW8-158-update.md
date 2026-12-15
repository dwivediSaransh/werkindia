# IW8-158: Build experience/education/course filter controls

Sprint: Sprint 8
Outcome: DONE

Implemented BuildExperienceEducationCourseFilterControlsComponent with fresher/experienced bucket, education qualification, and course filters with contextual facet counts, unit tests, and responsive layout.

```json
{
  "story_id": "IW8-158",
  "outcome": "DONE",
  "summary": "Implemented BuildExperienceEducationCourseFilterControlsComponent with fresher/experienced bucket, education qualification, and course filters with contextual facet counts, unit tests, and responsive layout.",
  "files_changed": [
    "C:\\Projects\\IndiaWorks\\src\\web\\src\\app\\features\\candidate\\build-experience-education-course-filter-controls\\build-experience-education-course-filter-controls.component.html",
    "C:\\Projects\\IndiaWorks\\src\\web\\src\\app\\features\\candidate\\build-experience-education-course-filter-controls\\build-experience-education-course-filter-controls.component.scss",
    "C:\\Projects\\IndiaWorks\\src\\web\\src\\app\\features\\candidate\\build-experience-education-course-filter-controls\\build-experience-education-course-filter-controls.component.spec.ts",
    "C:\\Projects\\IndiaWorks\\src\\web\\src\\app\\features\\candidate\\build-experience-education-course-filter-controls\\build-experience-education-course-filter-controls.component.ts"
  ],
  "verification": [
    "9c41fd3a3a5d: cwd=C:\\Projects\\IndiaWorks\\src\\web; argv=['C:\\\\nvm4w\\\\nodejs\\\\npm.CMD', 'run', 'build']; exit=0; ACs=['AC1', 'AC2', 'AC3', 'AC4', 'AC5', 'AC6', 'AC7', 'AC8']; output=verification/9c41fd3a3a5d.log",
    "5db2e0eece03: cwd=C:\\Projects\\IndiaWorks\\src\\web; argv=['C:\\\\nvm4w\\\\nodejs\\\\npm.CMD', 'test', '--', '--watch=false', '--include=**/build-experience-education-course-filter-controls*.spec.ts']; exit=0; ACs=['AC1', 'AC2', 'AC3', 'AC4', 'AC5', 'AC7']; output=verification/5db2e0eece03.log",
    "5b69eddc3289: cwd=C:\\Projects\\IndiaWorks\\src\\web; argv=['C:\\\\nvm4w\\\\nodejs\\\\npm.CMD', 'run', 'lint']; exit=0; ACs=['AC6', 'AC7', 'AC8']; output=verification/5b69eddc3289.log",
    "AC1: Component implements experience bucket (fresher/1-3/3-5/5+), education level, and course qualification filter controls with contextual counts from the feature store",
    "AC2: Component emits typed JobSearchInput containing experienceBucketIds, educationLevelIds, and courseCodeIds on selection and clear",
    "AC3: Component reflects store loading state and prevents double-submission while queries run",
    "AC4: Component renders clean fallback states and error-safe counts without console errors",
    "AC5: Component SCSS uses CSS grid and responsive breakpoint ensuring full usability at 390px width",
    "AC6: Uses existing JobSearchInput models and CandidateJobsFeatureStoreService without introducing new domain concepts or database schema",
    "AC7: Unit test suite in build-experience-education-course-filter-controls.component.spec.ts passes and ng build compiles successfully",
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
