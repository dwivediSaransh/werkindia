# IW8-247: Expose block and report GraphQL operations

Sprint: Sprint 13
Outcome: DONE

Verified GraphQL block and report rate limits and redaction. The final source builds and passes 29 E13 GraphQL tests and 9 report workflow tests. The earlier rate-limit snapshot passed the full 2,145-test technical suite with CI-configured LocalDB. The final pull request requires the same hosted technical suite and independent approval.

```json
{
  "story_id": "IW8-247",
  "outcome": "DONE",
  "summary": "Verified GraphQL block and report rate limits and redaction. The final source builds and passes 29 E13 GraphQL tests and 9 report workflow tests. The earlier rate-limit snapshot passed the full 2,145-test technical suite with CI-configured LocalDB. The final pull request requires the same hosted technical suite and independent approval.",
  "files_changed": [
    "README.md",
    "cron/story_runtime.py",
    "docs/sprints/Sprint_13/agent-packages/IW8-247.md",
    "src/backend/IndiaWorks.Api/GraphQL/E13/ImplementMutations.cs",
    "src/backend/IndiaWorks.Application/Features/E13/Add/AbuseRateLimitContracts.cs",
    "src/backend/IndiaWorks.Application/Features/E13/Add/AbuseRateLimitPolicy.cs",
    "src/backend/IndiaWorks.Application/Features/E13/MarketplaceReport/MarketplaceReportWorkflowService.cs",
    "tests/IndiaWorks.Application.Tests/E13/MarketplaceReportWorkflowTests.cs",
    "tests/IndiaWorks.IntegrationTests/GraphQL/E13/ExposeGraphQLTests.cs",
    "tests/IndiaWorks.IntegrationTests/GraphQL/E13/ImplementGraphQLTests.cs"
  ],
  "verification": [
    "24466159670d: cwd=.; argv=['dotnet.EXE', 'build', 'IndiaWorks.slnx', '-c', 'Release']; exit=0; ACs=['AC2', 'AC5']; output=verification/24466159670d.log",
    "9422fd8d37d2: cwd=.; argv=['dotnet.EXE', 'test', 'IndiaWorks.slnx', '-c', 'Release', '--no-build', '--filter', 'FullyQualifiedName~GraphQL.E13']; exit=0; ACs=['AC1', 'AC3', 'AC4']; output=verification/9422fd8d37d2.log",
    "e9d1a6309fd8: cwd=.; argv=['dotnet.EXE', 'build', 'IndiaWorks.slnx', '--configuration', 'Release', '--no-restore']; exit=0; ACs=['AC4']; output=verification/e9d1a6309fd8.log",
    "9c2829e2cdcd: cwd=.; argv=['dotnet.EXE', 'test', 'tests/IndiaWorks.IntegrationTests/IndiaWorks.IntegrationTests.csproj', '--configuration', 'Release', '--no-build', '--filter', 'FullyQualifiedName~GraphQL.E13']; exit=0; ACs=['AC1', 'AC2', 'AC3', 'AC4', 'AC5']; output=verification/9c2829e2cdcd.log",
    "9d10096d8ff1: cwd=.; argv=['python.EXE', '-m', 'unittest', 'discover', '-s', 'cron/tests']; exit=0; ACs=['AC3', 'AC4']; output=verification/9d10096d8ff1.log",
    "72eda54ef93d: cwd=.; argv=['dotnet.EXE', 'test', 'IndiaWorks.slnx', '--configuration', 'Release', '--no-build', '--filter', 'Lane!=ReleaseEvidence']; exit=0; ACs=['AC4']; output=verification/72eda54ef93d.log",
    "66f15c561cbe: cwd=.; argv=['dotnet.EXE', 'build', 'IndiaWorks.slnx', '--configuration', 'Release', '--no-restore']; exit=0; ACs=['AC4']; output=verification/66f15c561cbe.log",
    "603e9c6eb65e: cwd=.; argv=['dotnet.EXE', 'test', 'tests/IndiaWorks.IntegrationTests/IndiaWorks.IntegrationTests.csproj', '--configuration', 'Release', '--no-build', '--filter', 'FullyQualifiedName~GraphQL.E13']; exit=0; ACs=['AC1', 'AC2', 'AC3', 'AC4', 'AC5']; output=verification/603e9c6eb65e.log",
    "4e6c29e6f857: cwd=.; argv=['dotnet.EXE', 'test', 'tests/IndiaWorks.Application.Tests/IndiaWorks.Application.Tests.csproj', '--configuration', 'Release', '--no-build', '--filter', 'FullyQualifiedName~MarketplaceReportWorkflowTests']; exit=0; ACs=['AC3', 'AC4', 'AC5']; output=verification/4e6c29e6f857.log",
    "AC1: 603e9c6eb65e verifies authorization and the per-actor 30-block and shared 10-report quotas.",
    "AC2: 603e9c6eb65e and 4e6c29e6f857 verify successful persistence and unchanged record counts after throttling.",
    "AC3: Reused the existing GraphQL operations, application workflows and rate-limit service. No schema or migration change.",
    "AC4: 66f15c561cbe build, 603e9c6eb65e E13 tests, 4e6c29e6f857 report tests, and 9d10096d8ff1 cron tests. 72eda54ef93d passed the full LocalDB technical suite before the final redaction changes.",
    "AC5: 603e9c6eb65e and 4e6c29e6f857 verify user-supplied action/type/id and reason values are omitted from errors and report logs."
  ],
  "known_gaps": [
    "The shared abuse counter is process-local, per the existing rate-limit store.",
    "Production release qualification remains separate and requires the existing signed approval and GO evidence."
  ],
  "blocker": null,
  "notes": [
    "Host-generated inventory, proof records and outbox handoff.",
    "Delivery inventory compared against canonical baseline 74ff374adcf04e6b292ff0e964dd14f88c26c153."
  ],
  "obsidian_status": "OUTBOX",
  "graphify_status": "OUTBOX",
  "no_source_changes_required": false
}
```

No MCP sync claimed. Contract/rollout details, if applicable, must be recorded in the summary or AC explanations.
