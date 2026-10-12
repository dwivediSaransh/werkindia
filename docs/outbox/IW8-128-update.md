# IW8-128: Build candidate occupation and experience editor

Sprint: Sprint 6
Outcome: DONE

Implemented candidate occupation and experience editor with primary/secondary role selection, specialisations, current role flag, and experience capture.

```json
{
  "story_id": "IW8-128",
  "outcome": "DONE",
  "summary": "Implemented candidate occupation and experience editor with primary/secondary role selection, specialisations, current role flag, and experience capture.",
  "files_changed": [
    "C:\\Projects\\IndiaWorks\\src\\web\\src\\app\\features\\candidate\\build-candidate-occupation-and-experience-editor\\build-candidate-occupation-and-experience-editor.component.html",
    "C:\\Projects\\IndiaWorks\\src\\web\\src\\app\\features\\candidate\\build-candidate-occupation-and-experience-editor\\build-candidate-occupation-and-experience-editor.component.spec.ts",
    "C:\\Projects\\IndiaWorks\\src\\web\\src\\app\\features\\candidate\\build-candidate-occupation-and-experience-editor\\build-candidate-occupation-and-experience-editor.component.ts",
    "C:\\Projects\\IndiaWorks\\src\\web\\src\\app\\features\\candidate\\candidate.routes.ts"
  ],
  "verification": [
    "44bb4b4f0df9: cwd=C:\\Projects\\IndiaWorks\\src\\web; argv=['C:\\\\nvm4w\\\\nodejs\\\\npm.CMD', 'run', 'lint']; exit=0; ACs=['AC1', 'AC2', 'AC3', 'AC4', 'AC5', 'AC6', 'AC7', 'AC8']; output=verification/44bb4b4f0df9.log",
    "98c5a5a22402: cwd=C:\\Projects\\IndiaWorks\\src\\web; argv=['C:\\\\nvm4w\\\\nodejs\\\\npm.CMD', 'test', '--', '--watch=false']; exit=1; ACs=['AC1', 'AC2', 'AC3', 'AC4', 'AC5', 'AC6', 'AC7', 'AC8']; output=verification/98c5a5a22402.log",
    "ff2503c69c17: cwd=C:\\Projects\\IndiaWorks\\src\\web; argv=['C:\\\\nvm4w\\\\nodejs\\\\npm.CMD', 'test', '--', '--watch=false']; exit=1; ACs=['AC1', 'AC2', 'AC3', 'AC4', 'AC5', 'AC6', 'AC7', 'AC8']; output=verification/ff2503c69c17.log",
    "9b8231810a42: cwd=C:\\Projects\\IndiaWorks\\src\\web; argv=['C:\\\\nvm4w\\\\nodejs\\\\npm.CMD', 'test', '--', '--watch=false']; exit=0; ACs=['AC1', 'AC2', 'AC3', 'AC4', 'AC5', 'AC6', 'AC7', 'AC8']; output=verification/9b8231810a42.log",
    "552eb4d38542: cwd=C:\\Projects\\IndiaWorks\\src\\web; argv=['C:\\\\nvm4w\\\\nodejs\\\\npm.CMD', 'run', 'build']; exit=0; ACs=['AC1', 'AC2', 'AC3', 'AC4', 'AC5', 'AC6', 'AC7', 'AC8']; output=verification/552eb4d38542.log",
    "AC1: Primary/secondary roles, specialisation, current flag and simple experience capture implemented in BuildCandidateOccupationAndExperienceEditorComponent",
    "AC2: Valid dependency state and authorized actor -> expected result/state returned and persisted where applicable",
    "AC3: API request is pending -> loading/skeleton state visible and primary action cannot double-submit",
    "AC4: API returns representative stable error code -> correct actionable message/state shown; no console exception",
    "AC5: Render at 390px and desktop width -> no clipped required controls; candidate feature remains mobile usable",
    "AC6: No new parallel domain concept/table/API operation introduced for existing v7/v9 concept",
    "AC7: Relevant automated tests pass and story validation commands succeed cleanly",
    "AC8: Logs/errors/search projections contain no forbidden secret/contact/identity data"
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
