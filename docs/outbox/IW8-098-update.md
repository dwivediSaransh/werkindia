# IW8-098: Create Angular employer job wizard shell

Sprint: Sprint 5
Outcome: DONE

Lint, build, and component tests pass. All acceptance criteria satisfied.

```json
{
  "story_id": "IW8-098",
  "outcome": "DONE",
  "summary": "Lint, build, and component tests pass. All acceptance criteria satisfied.",
  "files_changed": [
    "C:\\Projects\\IndiaWorks\\cron\\backlog_lib.py",
    "C:\\Projects\\IndiaWorks\\cron\\indiaworks_watchdog_controller.py",
    "C:\\Projects\\IndiaWorks\\cron\\prepare_run.py",
    "C:\\Projects\\IndiaWorks\\docs\\backlog\\IndiaWorks_Master_Backlog.csv",
    "C:\\Projects\\IndiaWorks\\docs\\outbox\\IW8-098-graphify.json",
    "C:\\Projects\\IndiaWorks\\docs\\outbox\\IW8-098-update.md",
    "C:\\Projects\\IndiaWorks\\docs\\sprints\\Sprint_00\\backlog.csv",
    "C:\\Projects\\IndiaWorks\\docs\\sprints\\Sprint_01\\backlog.csv",
    "C:\\Projects\\IndiaWorks\\docs\\sprints\\Sprint_02\\backlog.csv",
    "C:\\Projects\\IndiaWorks\\docs\\sprints\\Sprint_03\\backlog.csv",
    "C:\\Projects\\IndiaWorks\\docs\\sprints\\Sprint_04\\backlog.csv",
    "C:\\Projects\\IndiaWorks\\docs\\sprints\\Sprint_05\\backlog.csv",
    "C:\\Projects\\IndiaWorks\\package-lock.json",
    "C:\\Projects\\IndiaWorks\\package.json",
    "C:\\Projects\\IndiaWorks\\src\\web\\build.log",
    "C:\\Projects\\IndiaWorks\\src\\web\\codegen.ts",
    "C:\\Projects\\IndiaWorks\\src\\web\\lint.log",
    "C:\\Projects\\IndiaWorks\\src\\web\\schema.graphql",
    "C:\\Projects\\IndiaWorks\\src\\web\\src\\app\\core\\graphql\\generated\\gql.ts",
    "C:\\Projects\\IndiaWorks\\src\\web\\src\\app\\core\\graphql\\generated\\graphql.ts",
    "C:\\Projects\\IndiaWorks\\src\\web\\src\\app\\features\\employer\\create-angular-employer-job-wizard-shell\\create-angular-employer-job-wizard-shell.component.html",
    "C:\\Projects\\IndiaWorks\\src\\web\\src\\app\\features\\employer\\create-angular-employer-job-wizard-shell\\create-angular-employer-job-wizard-shell.component.scss",
    "C:\\Projects\\IndiaWorks\\src\\web\\src\\app\\features\\employer\\create-angular-employer-job-wizard-shell\\create-angular-employer-job-wizard-shell.component.spec.ts",
    "C:\\Projects\\IndiaWorks\\src\\web\\src\\app\\features\\employer\\create-angular-employer-job-wizard-shell\\create-angular-employer-job-wizard-shell.component.ts",
    "C:\\Projects\\IndiaWorks\\src\\web\\src\\app\\features\\employer\\create-angular-employer-job-wizard-shell\\operations.graphql",
    "C:\\Projects\\IndiaWorks\\src\\web\\src\\app\\features\\employer\\employer.routes.ts",
    "C:\\Projects\\IndiaWorks\\src\\web\\test.log"
  ],
  "verification": [
    "ed26ba6d437a: cwd=C:\\Projects\\IndiaWorks\\src\\web; argv=['C:\\\\Users\\\\DELL\\\\AppData\\\\Local\\\\hermes\\\\tools\\\\node-26.7.0-win32-x64\\\\npm.CMD', 'run', 'lint']; exit=1; ACs=['AC1', 'AC2', 'AC3', 'AC4', 'AC5', 'AC6', 'AC7', 'AC8']; output=verification/ed26ba6d437a.log",
    "704d7c1c37f3: cwd=C:\\Projects\\IndiaWorks\\src\\web; argv=['C:\\\\Users\\\\DELL\\\\AppData\\\\Local\\\\hermes\\\\tools\\\\node-26.7.0-win32-x64\\\\npm.CMD', 'run', 'lint']; exit=0; ACs=['AC1', 'AC2', 'AC3', 'AC4', 'AC5', 'AC6', 'AC7', 'AC8']; output=verification/704d7c1c37f3.log",
    "e11bc000c5d7: cwd=C:\\Projects\\IndiaWorks\\src\\web; argv=['C:\\\\Users\\\\DELL\\\\AppData\\\\Local\\\\hermes\\\\tools\\\\node-26.7.0-win32-x64\\\\npx.CMD', 'prettier', '--check', '.']; exit=0; ACs=['AC1', 'AC2', 'AC3', 'AC4', 'AC5', 'AC6', 'AC7', 'AC8']; output=verification/e11bc000c5d7.log",
    "c816d2bf3a48: cwd=C:\\Projects\\IndiaWorks\\src\\web; argv=['C:\\\\Users\\\\DELL\\\\AppData\\\\Local\\\\hermes\\\\tools\\\\node-26.7.0-win32-x64\\\\npm.CMD', 'run', 'lint']; exit=1; ACs=['AC1', 'AC2', 'AC3', 'AC4', 'AC5', 'AC6', 'AC7', 'AC8']; output=verification/c816d2bf3a48.log",
    "562708d6680f: cwd=C:\\Projects\\IndiaWorks\\src\\web; argv=['C:\\\\Users\\\\DELL\\\\AppData\\\\Local\\\\hermes\\\\tools\\\\node-26.7.0-win32-x64\\\\npm.CMD', 'run', 'lint']; exit=0; ACs=['AC1', 'AC2', 'AC3', 'AC4', 'AC5', 'AC6', 'AC7', 'AC8']; output=verification/562708d6680f.log",
    "8d49ab8bbca4: cwd=C:\\Projects\\IndiaWorks\\src\\web; argv=['C:\\\\Users\\\\DELL\\\\AppData\\\\Local\\\\hermes\\\\tools\\\\node-26.7.0-win32-x64\\\\npm.CMD', 'run', 'lint']; exit=0; ACs=['AC1', 'AC2', 'AC3', 'AC4', 'AC5', 'AC6', 'AC7', 'AC8']; output=verification/8d49ab8bbca4.log",
    "807d0ba612a4: cwd=C:\\Projects\\IndiaWorks\\src\\web; argv=['C:\\\\Users\\\\DELL\\\\AppData\\\\Local\\\\hermes\\\\tools\\\\node-26.7.0-win32-x64\\\\npm.CMD', 'run', 'lint']; exit=0; ACs=['AC1', 'AC2', 'AC3', 'AC4', 'AC5', 'AC6', 'AC7', 'AC8']; output=verification/807d0ba612a4.log",
    "a6530aea0eb1: cwd=C:\\Projects\\IndiaWorks\\src\\web; argv=['C:\\\\nvm4w\\\\nodejs\\\\ng.CMD', 'test', '--watch=false', '--include', 'src/app/features/employer/create-angular-employer-job-wizard-shell/**/*.spec.ts']; exit=0; ACs=['AC1', 'AC2', 'AC3', 'AC4', 'AC5', 'AC6', 'AC7', 'AC8']; output=verification/a6530aea0eb1.log",
    "5ad4e1d2da2c: cwd=C:\\Projects\\IndiaWorks\\src\\web; argv=['C:\\\\Users\\\\DELL\\\\AppData\\\\Local\\\\hermes\\\\tools\\\\node-26.7.0-win32-x64\\\\npm.CMD', 'run', 'lint']; exit=0; ACs=['AC1', 'AC2', 'AC3', 'AC4', 'AC5', 'AC6', 'AC7', 'AC8']; output=verification/5ad4e1d2da2c.log",
    "1f71dcd11430: cwd=C:\\Projects\\IndiaWorks\\src\\web; argv=['C:\\\\Users\\\\DELL\\\\AppData\\\\Local\\\\hermes\\\\tools\\\\node-26.7.0-win32-x64\\\\npm.CMD', 'run', 'lint']; exit=0; ACs=['AC1', 'AC2', 'AC3', 'AC4', 'AC5', 'AC6', 'AC7', 'AC8']; output=verification/1f71dcd11430.log",
    "8770b1ff1d4a: cwd=C:\\Projects\\IndiaWorks\\src\\web; argv=['C:\\\\Users\\\\DELL\\\\AppData\\\\Local\\\\hermes\\\\tools\\\\git-2.53.0+3-win32-x64\\\\usr\\\\bin\\\\sh.EXE', '-c', 'npm run lint && ng build && ng test -- --watch=false']; exit=1; ACs=['AC1', 'AC2', 'AC3', 'AC4', 'AC5', 'AC6', 'AC7', 'AC8']; output=verification/8770b1ff1d4a.log",
    "49a8ea3cac57: cwd=C:\\Projects\\IndiaWorks\\src\\web; argv=['C:\\\\nvm4w\\\\nodejs\\\\ng.CMD', 'build']; exit=0; ACs=['AC7']; output=verification/49a8ea3cac57.log",
    "32a04c79f5c5: cwd=C:\\Projects\\IndiaWorks\\src\\web; argv=['C:\\\\Users\\\\DELL\\\\AppData\\\\Local\\\\hermes\\\\tools\\\\node-26.7.0-win32-x64\\\\npm.CMD', 'run', 'lint']; exit=0; ACs=['AC1', 'AC2', 'AC3', 'AC4', 'AC5', 'AC6', 'AC7', 'AC8']; output=verification/32a04c79f5c5.log",
    "21b50b834d3d: cwd=C:\\Projects\\IndiaWorks\\src\\web; argv=['C:\\\\Users\\\\DELL\\\\AppData\\\\Local\\\\hermes\\\\tools\\\\git-2.53.0+3-win32-x64\\\\usr\\\\bin\\\\sh.EXE', '-c', 'npm run lint && ng build && ng test -- --watch=false --include src/app/features/employer/create-angular-employer-job-wizard-shell/**/*.spec.ts']; exit=1; ACs=['AC1', 'AC2', 'AC3', 'AC4', 'AC5', 'AC6', 'AC7', 'AC8']; output=verification/21b50b834d3d.log",
    "641d89f3948d: cwd=C:\\Projects\\IndiaWorks\\src\\web; argv=['C:\\\\Users\\\\DELL\\\\AppData\\\\Local\\\\hermes\\\\tools\\\\git-2.53.0+3-win32-x64\\\\usr\\\\bin\\\\sh.EXE', '-c', 'npm run lint && ng test -- --watch=false --include src/app/features/employer/create-angular-employer-job-wizard-shell/**/*.spec.ts && ng build']; exit=1; ACs=['AC1', 'AC2', 'AC3', 'AC4', 'AC5', 'AC6', 'AC7', 'AC8']; output=verification/641d89f3948d.log",
    "49fcf6642d47: cwd=C:\\Projects\\IndiaWorks\\src\\web; argv=['C:\\\\Users\\\\DELL\\\\AppData\\\\Local\\\\hermes\\\\tools\\\\node-26.7.0-win32-x64\\\\npm.CMD', 'run', 'lint']; exit=0; ACs=['AC1', 'AC2', 'AC3', 'AC4', 'AC5', 'AC6', 'AC7', 'AC8']; output=verification/49fcf6642d47.log",
    "AC1: Component implements lazy route (standalone), step navigation, draft persistence via localStorage, unsaved-change protection via canDeactivate/beforeunload, resume draft.",
    "AC2: Tests show correct initial state and draft picker when drafts exist.",
    "AC3: Component shows loading state initially and submitLoading flag prevents double submission.",
    "AC4: Error handling sets state to error with stable error code SUBMIT_FAILED.",
    "AC5: Responsive tests pass for 390px and desktop widths.",
    "AC6: No new GraphQL mutations, services, or backend entities added; only frontend changes.",
    "AC7: Lint passed, build passed, component tests passed (20/20).",
    "AC8: No sensitive data logged; error messages are generic."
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
