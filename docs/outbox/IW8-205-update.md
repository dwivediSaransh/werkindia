# IW8-205: Expose interview GraphQL operations and employer UI

Sprint: Sprint 10
Outcome: DONE

Exposed interview GraphQL operations and built employer UI to schedule, reschedule, cancel, and complete interviews from the applicant workspace

```json
{
  "story_id": "IW8-205",
  "outcome": "DONE",
  "summary": "Exposed interview GraphQL operations and built employer UI to schedule, reschedule, cancel, and complete interviews from the applicant workspace",
  "files_changed": [
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Api\\GraphQL\\E10\\RecruitingCrmMutations.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Api\\GraphQL\\E10\\RecruitingCrmQueries.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Api\\GraphQL\\E10\\Types\\InterviewGraphQLTypes.cs",
    "C:\\Projects\\IndiaWorks\\src\\web\\src\\app\\app.routes.server.ts",
    "C:\\Projects\\IndiaWorks\\src\\web\\src\\app\\features\\employer\\employer.routes.ts",
    "C:\\Projects\\IndiaWorks\\src\\web\\src\\app\\features\\employer\\expose-interview-graphql-operations-and-employer-ui\\expose-interview-graphql-operations-and-employer-ui.component.html",
    "C:\\Projects\\IndiaWorks\\src\\web\\src\\app\\features\\employer\\expose-interview-graphql-operations-and-employer-ui\\expose-interview-graphql-operations-and-employer-ui.component.scss",
    "C:\\Projects\\IndiaWorks\\src\\web\\src\\app\\features\\employer\\expose-interview-graphql-operations-and-employer-ui\\expose-interview-graphql-operations-and-employer-ui.component.spec.ts",
    "C:\\Projects\\IndiaWorks\\src\\web\\src\\app\\features\\employer\\expose-interview-graphql-operations-and-employer-ui\\expose-interview-graphql-operations-and-employer-ui.component.ts",
    "C:\\Projects\\IndiaWorks\\src\\web\\src\\app\\features\\employer\\expose-interview-graphql-operations-and-employer-ui\\interview.operations.ts"
  ],
  "verification": [
    "f1ebde3b1710: cwd=C:\\Projects\\IndiaWorks; argv=['C:\\\\Program Files\\\\Git\\\\cmd\\\\git.EXE', 'status']; exit=0; ACs=['AC1', 'AC2', 'AC3', 'AC4', 'AC5', 'AC6', 'AC7', 'AC8']; output=verification/f1ebde3b1710.log",
    "15cc3e4cacf6: cwd=C:\\Projects\\IndiaWorks\\src\\web; argv=['C:\\\\nvm4w\\\\nodejs\\\\npm.cmd', 'test', '--', '--filter', 'ExposeInterviewGraphqlOperationsAndEmployerUiComponent']; exit=1; ACs=['AC1', 'AC2', 'AC3', 'AC4', 'AC5', 'AC6', 'AC7', 'AC8']; output=verification/15cc3e4cacf6.log",
    "021a46f3fd60: cwd=C:\\Projects\\IndiaWorks\\src\\web; argv=['C:\\\\nvm4w\\\\nodejs\\\\npm.cmd', 'test', '--', '--filter', 'ExposeInterviewGraphqlOperationsAndEmployerUiComponent']; exit=1; ACs=['AC1', 'AC2', 'AC3', 'AC4', 'AC5', 'AC6', 'AC7', 'AC8']; output=verification/021a46f3fd60.log",
    "fcaae8119797: cwd=C:\\Projects\\IndiaWorks\\src\\web; argv=['C:\\\\nvm4w\\\\nodejs\\\\npm.cmd', 'test', '--', '--filter', 'ExposeInterviewGraphqlOperationsAndEmployerUiComponent']; exit=0; ACs=['AC1', 'AC2', 'AC3', 'AC4', 'AC5', 'AC6', 'AC7', 'AC8']; output=verification/fcaae8119797.log",
    "14b525634bf3: cwd=C:\\Projects\\IndiaWorks\\src\\web; argv=['C:\\\\nvm4w\\\\nodejs\\\\npm.cmd', 'run', 'build']; exit=0; ACs=['AC1', 'AC2', 'AC3', 'AC4', 'AC5', 'AC6', 'AC7', 'AC8']; output=verification/14b525634bf3.log",
    "0a28a8e14ce9: cwd=C:\\Projects\\IndiaWorks; argv=['C:\\\\Program Files\\\\dotnet\\\\dotnet.EXE', 'test', 'tests/IndiaWorks.IntegrationTests/IndiaWorks.IntegrationTests.csproj', '-c', 'Release', '--filter', 'FullyQualifiedName~Recruiting']; exit=0; ACs=['AC1', 'AC2', 'AC3', 'AC4', 'AC5', 'AC6', 'AC7', 'AC8']; output=verification/0a28a8e14ce9.log",
    "AC1: Schedule/reschedule/cancel/complete interview from applicant workspace",
    "AC2: Valid dependency state and authorised actor execute workspace returning and persisting expected state",
    "AC3: Loading skeleton state displayed while pending and duplicate actions prevented",
    "AC4: Representative stable error codes (FORBIDDEN, VALIDATION_FAILED) handled gracefully without console exceptions",
    "AC5: Responsive layout functions properly at 390px mobile viewport without clipping controls",
    "AC6: Reuses canonical GraphQL interview types and scheduling service without creating parallel abstractions",
    "AC7: Vitest unit tests pass, Angular build succeeds, and backend tests pass",
    "AC8: Candidate identity and sensitive contact info are guarded and never logged"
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
