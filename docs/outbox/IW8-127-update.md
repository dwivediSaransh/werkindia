# IW8-127: Build candidate profile completion shell

Sprint: Sprint 6
Outcome: DONE

Implemented candidate profile completion shell with mobile-friendly hub showing optional sections and completion percentage without blocking jobs. Fixed lint and test issues in candidate-profile-gql.service.spec.ts.

```json
{
  "story_id": "IW8-127",
  "outcome": "DONE",
  "summary": "Implemented candidate profile completion shell with mobile-friendly hub showing optional sections and completion percentage without blocking jobs. Fixed lint and test issues in candidate-profile-gql.service.spec.ts.",
  "files_changed": [
    "C:\\Projects\\IndiaWorks\\src\\web\\src\\app\\features\\candidate\\build-candidate-profile-completion-shell\\build-candidate-profile-completion-shell.component.html",
    "C:\\Projects\\IndiaWorks\\src\\web\\src\\app\\features\\candidate\\build-candidate-profile-completion-shell\\build-candidate-profile-completion-shell.component.spec.ts",
    "C:\\Projects\\IndiaWorks\\src\\web\\src\\app\\features\\candidate\\build-candidate-profile-completion-shell\\build-candidate-profile-completion-shell.component.ts",
    "C:\\Projects\\IndiaWorks\\src\\web\\src\\app\\features\\candidate\\candidate.routes.ts",
    "C:\\Projects\\IndiaWorks\\src\\web\\src\\app\\features\\candidate\\services\\candidate-profile-gql.service.spec.ts",
    "C:\\Projects\\IndiaWorks\\src\\web\\src\\app\\features\\candidate\\services\\candidate-profile-gql.service.ts"
  ],
  "verification": [
    "cb12b14a50cb: cwd=C:\\Projects\\IndiaWorks\\src\\web; argv=['C:\\\\Users\\\\DELL\\\\AppData\\\\Local\\\\hermes\\\\tools\\\\node-26.7.0-win32-x64\\\\npm.CMD', 'run', 'lint']; exit=1; ACs=['AC1', 'AC2', 'AC3', 'AC4', 'AC5', 'AC6', 'AC7', 'AC8']; output=verification/cb12b14a50cb.log",
    "6ae317fe5633: cwd=C:\\Projects\\IndiaWorks\\src\\web; argv=['C:\\\\Users\\\\DELL\\\\AppData\\\\Local\\\\hermes\\\\tools\\\\node-26.7.0-win32-x64\\\\npm.CMD', 'run', 'lint']; exit=0; ACs=['AC1', 'AC2', 'AC3', 'AC4', 'AC5', 'AC6', 'AC7', 'AC8']; output=verification/6ae317fe5633.log",
    "46176c25876f: cwd=C:\\Projects\\IndiaWorks\\src\\web; argv=['C:\\\\Users\\\\DELL\\\\AppData\\\\Local\\\\hermes\\\\tools\\\\node-26.7.0-win32-x64\\\\npm.CMD', 'test', '--', '--watch=false']; exit=1; ACs=['AC1', 'AC2', 'AC3', 'AC4', 'AC5', 'AC6', 'AC7', 'AC8']; output=verification/46176c25876f.log",
    "679801d73a00: cwd=C:\\Projects\\IndiaWorks\\src\\web; argv=['C:\\\\Users\\\\DELL\\\\AppData\\\\Local\\\\hermes\\\\tools\\\\node-26.7.0-win32-x64\\\\npm.CMD', 'test', '--', '--watch=false']; exit=0; ACs=['AC1', 'AC2', 'AC3', 'AC4', 'AC5', 'AC6', 'AC7', 'AC8']; output=verification/679801d73a00.log",
    "3369890978ab: cwd=C:\\Projects\\IndiaWorks\\src\\web; argv=['C:\\\\Users\\\\DELL\\\\AppData\\\\Local\\\\hermes\\\\tools\\\\node-26.7.0-win32-x64\\\\npm.CMD', 'run', 'build']; exit=0; ACs=['AC1', 'AC2', 'AC3', 'AC4', 'AC5', 'AC6', 'AC7', 'AC8']; output=verification/3369890978ab.log",
    "AC1: Mobile-friendly profile hub showing optional sections and completion without blocking jobs implemented in BuildCandidateProfileCompletionShellComponent",
    "AC2: Expected result/state returned and persisted where applicable - verified through service tests",
    "AC3: Loading/skeleton state visible and primary action cannot double-submit - implemented with loading state and subscription handling",
    "AC4: Correct actionable message/state shown for stable error codes; no console exception - error handling in component and service",
    "AC5: No clipped required controls at 390px and desktop width; candidate feature remains mobile usable - responsive grid layout",
    "AC6: No new parallel domain concept/table/API operation introduced for existing v7/v9 concept - reused existing GraphQL service",
    "AC7: Relevant automated tests pass and story validation commands succeed - lint, test, and build all pass",
    "AC8: Logs/errors/search projections contain no forbidden secret/contact/identity data - no sensitive data in logs or templates"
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
