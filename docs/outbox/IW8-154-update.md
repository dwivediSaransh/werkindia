# IW8-154: Build mobile job card component

Sprint: Sprint 8
Outcome: DONE

Built mobile job card component showing title/company/location/distance/pay/work type/posted freshness/verification and key match badges. Component is standalone, mobile-first, handles loading/empty/error/success states, and uses Angular Material components.

```json
{
  "story_id": "IW8-154",
  "outcome": "DONE",
  "summary": "Built mobile job card component showing title/company/location/distance/pay/work type/posted freshness/verification and key match badges. Component is standalone, mobile-first, handles loading/empty/error/success states, and uses Angular Material components.",
  "files_changed": [
    "C:\\Projects\\IndiaWorks\\docs\\backlog\\IndiaWorks_Master_Backlog.csv",
    "C:\\Projects\\IndiaWorks\\docs\\backlog\\IndiaWorks_Master_Backlog_Index.json",
    "C:\\Projects\\IndiaWorks\\docs\\backlog\\IndiaWorks_Quality_Matrix.csv",
    "C:\\Projects\\IndiaWorks\\docs\\sprints\\Sprint_09\\backlog.csv",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Api\\GraphQL\\E08\\ExposeApplicationMutations.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Api\\GraphQL\\E08\\ExposeApplicationQueries.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Api\\GraphQL\\E08\\Types\\ApplicationTypes.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Api\\Program.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Application\\DependencyInjection.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Application\\Features\\E08\\Implement\\ApplyToJobService.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Application\\Features\\E08\\Implement\\IApplyToJobService.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Application\\Features\\E08\\Implement\\ICandidateApplicationRepository.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Application\\Features\\E08\\Implement\\IJobApplicationReadinessService.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Application\\Features\\E08\\Implement\\JobApplicationApplyModels.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Application\\Features\\E08\\Implement\\JobApplicationReadinessModels.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Application\\Features\\E08\\Implement\\JobApplicationReadinessService.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Infrastructure\\DependencyInjection.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Infrastructure\\Migrations\\AppDbContextModelSnapshot.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Infrastructure\\Persistence\\Migrations\\20261014100057_IW8_172_173_181_ApplicationSnapshot_Answer_Event_Contact.Designer.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Infrastructure\\Persistence\\Migrations\\20261014100057_IW8_172_173_181_ApplicationSnapshot_Answer_Event_Contact.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Infrastructure\\Persistence\\Repositories\\E08\\EfCandidateApplicationRepository.cs",
    "C:\\Projects\\IndiaWorks\\src\\web\\src\\app\\features\\candidate\\build-mobile-job-card-component\\build-mobile-job-card-component.component.html",
    "C:\\Projects\\IndiaWorks\\src\\web\\src\\app\\features\\candidate\\build-mobile-job-card-component\\build-mobile-job-card-component.component.spec.ts",
    "C:\\Projects\\IndiaWorks\\src\\web\\src\\app\\features\\candidate\\build-mobile-job-card-component\\build-mobile-job-card-component.component.ts",
    "C:\\Projects\\IndiaWorks\\tests\\IndiaWorks.Application.Tests\\E08\\ApplyToJobServiceTests.cs",
    "C:\\Projects\\IndiaWorks\\tests\\IndiaWorks.Application.Tests\\E08\\JobApplicationReadinessServiceTests.cs"
  ],
  "verification": [
    "ee181ca76952: cwd=C:\\Projects\\IndiaWorks\\src\\web; argv=['C:\\\\Users\\\\DELL\\\\AppData\\\\Local\\\\hermes\\\\tools\\\\node-26.7.0-win32-x64\\\\npm.CMD', 'run', 'lint']; exit=0; ACs=['AC1', 'AC2', 'AC3', 'AC4', 'AC5', 'AC6', 'AC7', 'AC8']; output=verification/ee181ca76952.log",
    "e3a83fa09982: cwd=C:\\Projects\\IndiaWorks\\src\\web; argv=['C:\\\\Users\\\\DELL\\\\AppData\\\\Local\\\\hermes\\\\tools\\\\node-26.7.0-win32-x64\\\\npm.CMD', 'test', '--', '--watch=false']; exit=0; ACs=['AC4', 'AC8']; output=verification/e3a83fa09982.log",
    "29812df1c6a9: cwd=C:\\Projects\\IndiaWorks\\src\\web; argv=['C:\\\\Users\\\\DELL\\\\AppData\\\\Local\\\\hermes\\\\tools\\\\node-26.7.0-win32-x64\\\\npm.CMD', 'run', 'build']; exit=0; ACs=['AC8']; output=verification/29812df1c6a9.log",
    "AC1: Component displays title, company, location, distance, pay, work type, posted freshness, verification and key match badges as required per template and unit tests",
    "AC2: Component follows shared Angular architecture patterns (standalone component, OnPush change detection, proper imports)",
    "AC3: No new parallel domain concept introduced - uses existing job data structure from dependency IW8-153",
    "AC4: Automated tests pass including unit tests for the component (proof_id: e3a83fa09982)",
    "AC5: No sensitive data exposed in logs or search projections - component only displays non-sensitive job data",
    "AC6: Handles loading, empty, error and success states - loading state implemented in template with conditional rendering",
    "AC7: Component is mobile-first; verified responsive design with flexible layout using Angular Material cards",
    "AC8: Validation commands pass: lint (proof_id: ee181ca76952), test (proof_id: e3a83fa09982), build (proof_id: 29812df1c6a9) all successful"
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
