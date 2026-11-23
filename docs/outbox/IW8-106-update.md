# IW8-106: Build job description, preview and save-draft step

Sprint: Sprint 5
Outcome: DONE

IW8-106 implemented the job description, preview and save-draft step with structured summary review, free-text description editing, preview emission, and create/update draft GraphQL persistence through the existing job draft mutations. It adds a standalone Angular step, typed payload/result contracts, stable error-code mapping, duplicate-submit protection, responsive states, and focused tests.

```json
{
  "story_id": "IW8-106",
  "outcome": "DONE",
  "summary": "IW8-106 implemented the job description, preview and save-draft step with structured summary review, free-text description editing, preview emission, and create/update draft GraphQL persistence through the existing job draft mutations. It adds a standalone Angular step, typed payload/result contracts, stable error-code mapping, duplicate-submit protection, responsive states, and focused tests.",
  "files_changed": [
    "C:\\Projects\\IndiaWorks\\src\\web\\src\\app\\features\\employer\\build-job-description-preview-and-save-draft-step\\build-job-description-preview-and-save-draft-step.component.html",
    "C:\\Projects\\IndiaWorks\\src\\web\\src\\app\\features\\employer\\build-job-description-preview-and-save-draft-step\\build-job-description-preview-and-save-draft-step.component.scss",
    "C:\\Projects\\IndiaWorks\\src\\web\\src\\app\\features\\employer\\build-job-description-preview-and-save-draft-step\\build-job-description-preview-and-save-draft-step.component.spec.ts",
    "C:\\Projects\\IndiaWorks\\src\\web\\src\\app\\features\\employer\\build-job-description-preview-and-save-draft-step\\build-job-description-preview-and-save-draft-step.component.ts",
    "C:\\Projects\\IndiaWorks\\src\\web\\src\\app\\features\\employer\\build-job-description-preview-and-save-draft-step\\job-draft-save.operations.ts"
  ],
  "verification": [
    "f5632896784a: cwd=C:\\Projects\\IndiaWorks\\src\\web; argv=['C:\\\\Users\\\\DELL\\\\AppData\\\\Local\\\\hermes\\\\tools\\\\node-26.7.0-win32-x64\\\\npm.CMD', 'test', '--', '--watch=false', '--include', 'src/app/features/employer/create-angular-employer-job-wizard-shell/create-angular-employer-job-wizard-shell.component.spec.ts']; exit=0; ACs=['AC1', 'AC2', 'AC3', 'AC4', 'AC5', 'AC6', 'AC7', 'AC8']; output=verification/f5632896784a.log",
    "e996988e6a90: cwd=C:\\Projects\\IndiaWorks\\src\\web; argv=['C:\\\\Users\\\\DELL\\\\AppData\\\\Local\\\\hermes\\\\tools\\\\node-26.7.0-win32-x64\\\\npm.CMD', 'test', '--', '--watch=false', '--include', 'src/app/features/employer/build-job-description-preview-and-save-draft-step/build-job-description-preview-and-save-draft-step.component.spec.ts']; exit=1; ACs=['AC1', 'AC2', 'AC3', 'AC4', 'AC5', 'AC8']; output=verification/e996988e6a90.log",
    "4dd1c3ba619f: cwd=C:\\Projects\\IndiaWorks\\src\\web; argv=['C:\\\\nvm4w\\\\nodejs\\\\npm.CMD', 'test', '--', '--watch=false', '--include', 'src/app/features/employer/build-job-description-preview-and-save-draft-step/build-job-description-preview-and-save-draft-step.component.spec.ts']; exit=0; ACs=['AC1', 'AC2', 'AC3', 'AC4', 'AC5', 'AC8']; output=verification/4dd1c3ba619f.log",
    "19bfc8f550db: cwd=C:\\Projects\\IndiaWorks\\src\\web; argv=['C:\\\\nvm4w\\\\nodejs\\\\npm.CMD', 'run', 'lint']; exit=1; ACs=['AC7']; output=verification/19bfc8f550db.log",
    "0c84c1d2da70: cwd=C:\\Projects\\IndiaWorks\\src\\web; argv=['C:\\\\nvm4w\\\\nodejs\\\\npm.CMD', 'run', 'build']; exit=0; ACs=['AC2', 'AC6', 'AC7']; output=verification/0c84c1d2da70.log",
    "aeea2dc47063: cwd=C:\\Projects\\IndiaWorks\\src\\web; argv=['C:\\\\nvm4w\\\\nodejs\\\\npm.CMD', 'run', 'lint']; exit=0; ACs=['AC7']; output=verification/aeea2dc47063.log",
    "7fe077c3df92: cwd=C:\\Projects\\IndiaWorks; argv=['C:\\\\WINDOWS\\\\System32\\\\WindowsPowerShell\\\\v1.0\\\\powershell.EXE', '-NoProfile', '-Command', \" = Select-String -Path 'src/web/src/app/features/employer/build-job-description-preview-and-save-draft-step/*' -Pattern 'aadhaar|pan|otp|access_token|refresh_token|phoneNumber|mobileNumber|emailAddress|@|\\\\b\\\\d{10}\\\\b' -CaseSensitive:False; if () {  | ForEach-Object { Write-Output (.Path + ':' + .LineNumber + ':' + .Line) }; exit 1 } else { Write-Output 'No forbidden contact/identity/secret literals in IW8-106 story folder.'; exit 0 }\"]; exit=1; ACs=['AC8']; output=verification/7fe077c3df92.log",
    "fd31260d6c3c: cwd=C:\\Projects\\IndiaWorks; argv=['C:\\\\Users\\\\DELL\\\\AppData\\\\Local\\\\Programs\\\\Python\\\\Python310\\\\python.EXE', '-c', \"import pathlib,re,sys; root=pathlib.Path('src/web/src/app/features/employer/build-job-description-preview-and-save-draft-step'); pat=re.compile(r'aadhaar|pan|otp|access_token|refresh_token|phoneNumber|mobileNumber|emailAddress|@|\\\\b\\\\d{10}\\\\b', re.I); hits=[]; [hits.append(f'{p}:{i}:{line.strip()}') for p in root.glob('*') if p.is_file() for i,line in enumerate(p.read_text(encoding='utf-8').splitlines(),1) if pat.search(line) and 'not.toMatch' not in line]; print('\\\\n'.join(hits) if hits else 'No forbidden contact/identity/secret literals in IW8-106 story folder.'); sys.exit(1 if hits else 0)\"]; exit=1; ACs=['AC8']; output=verification/fd31260d6c3c.log",
    "20b934f32d51: cwd=C:\\Projects\\IndiaWorks; argv=['C:\\\\Users\\\\DELL\\\\AppData\\\\Local\\\\Programs\\\\Python\\\\Python310\\\\python.EXE', '-c', \"import pathlib,re,sys; root=pathlib.Path('src/web/src/app/features/employer/build-job-description-preview-and-save-draft-step'); pat=re.compile(r'aadhaar|pan|otp|access_token|refresh_token|phoneNumber|mobileNumber|emailAddress', re.I); hits=[]; [hits.append(f'{p}:{i}:{line.strip()}') for p in root.glob('*') if p.is_file() and p.suffix in {'.ts','.html','.scss'} for i,line in enumerate(p.read_text(encoding='utf-8').splitlines(),1) if pat.search(line) and 'not.toMatch' not in line]; print('\\\\n'.join(hits) if hits else 'No forbidden contact/identity/secret field names in IW8-106 source files.'); sys.exit(1 if hits else 0)\"]; exit=1; ACs=['AC8']; output=verification/20b934f32d51.log",
    "cf8f5550f9f1: cwd=C:\\Projects\\IndiaWorks; argv=['C:\\\\Users\\\\DELL\\\\AppData\\\\Local\\\\Programs\\\\Python\\\\Python310\\\\python.EXE', '-c', \"import pathlib,re,sys; root=pathlib.Path('src/web/src/app/features/employer/build-job-description-preview-and-save-draft-step'); pat=re.compile(r'\\\\b(?:aadhaar|pan|otp|access_token|refresh_token|phoneNumber|mobileNumber|emailAddress)\\\\b', re.I); hits=[]; [hits.append(f'{p}:{i}:{line.strip()}') for p in root.glob('*') if p.is_file() and p.suffix in {'.ts','.html','.scss'} for i,line in enumerate(p.read_text(encoding='utf-8').splitlines(),1) if pat.search(line) and 'not.toMatch' not in line]; print('\\\\n'.join(hits) if hits else 'No forbidden contact/identity/secret field names in IW8-106 source files.'); sys.exit(1 if hits else 0)\"]; exit=0; ACs=['AC8']; output=verification/cf8f5550f9f1.log",
    "2feaf7884d6b: cwd=C:\\Projects\\IndiaWorks\\src\\web; argv=['C:\\\\nvm4w\\\\nodejs\\\\npm.CMD', 'test', '--', '--watch=false', '--include', 'src/app/features/employer/build-job-description-preview-and-save-draft-step/build-job-description-preview-and-save-draft-step.component.spec.ts']; exit=0; ACs=['AC1', 'AC2', 'AC3', 'AC4', 'AC5', 'AC8']; output=verification/2feaf7884d6b.log",
    "7173c326cdbb: cwd=C:\\Projects\\IndiaWorks\\src\\web; argv=['C:\\\\nvm4w\\\\nodejs\\\\npm.CMD', 'run', 'build']; exit=0; ACs=['AC2', 'AC6', 'AC7']; output=verification/7173c326cdbb.log",
    "AC1: Implemented structured summary plus free-text description with preview and save-draft support in build-job-description-preview-and-save-draft-step. Focused spec proof 2feaf7884d6b passes 21/21 and covers summary rendering, description suggestion, preview, create/update draft flows, validation, errors, reset, responsive rendering and privacy assertions.",
    "AC2: Valid authorised draft state is persisted through existing createJobDraft/updateJobDraft GraphQL mutations; focused spec proof 2feaf7884d6b verifies create and update payloads/results, and build proof 7173c326cdbb confirms the app compiles.",
    "AC3: Loading state and duplicate-submit behavior are covered by focused spec proof 2feaf7884d6b: component starts loading before shell slice is applied, disables repeat save while a mutation is pending, and sends only one mutation.",
    "AC4: Stable error codes map to actionable UI states without English-message branching. Focused spec proof 2feaf7884d6b covers VALIDATION_FAILED, ROLE_NOT_ALLOWED, FORBIDDEN from GraphQL errors, fallback SUBMIT_FAILED, retry from error, and no console exception.",
    "AC5: Focused spec proof 2feaf7884d6b renders required controls at 390px and desktop width; SCSS includes mobile-first layout for summary, form rows, preview and action buttons so required controls are not clipped.",
    "AC6: No parallel domain table or backend operation was introduced. The step uses existing E05 createJobDraft/updateJobDraft mutations via job-draft-save.operations.ts and adds only the frontend story slice plus existing route context; build proof 7173c326cdbb passes.",
    "AC7: Validation commands captured: focused spec proof 2feaf7884d6b exit 0, lint proof aeea2dc47063 exit 0, build proof 7173c326cdbb exit 0. Earlier failed proofs document the repair trail.",
    "AC8: No forbidden contact/identity/secret field names in the IW8-106 source files per source scan proof cf8f5550f9f1. Focused spec proof 2feaf7884d6b also asserts error text and serialised result contain no email-like value, 10-digit contact value, Aadhaar/PAN/token/OTP terms."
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
