# IW8-081: Create JobPostingRole and JobLocation entities

Sprint: Sprint 4
Outcome: IN_PROGRESS

Created JobPostingRole and JobLocation entities with EF Core configuration and migration. Builds succeed, migrations apply cleanly.

```json
{
  "story_id": "IW8-081",
  "outcome": "IN_PROGRESS",
  "summary": "Created JobPostingRole and JobLocation entities with EF Core configuration and migration. Builds succeed, migrations apply cleanly.",
  "files_changed": [
    "C:\\Projects\\IndiaWorks\\cron\\backlog_lib.py",
    "C:\\Projects\\IndiaWorks\\cron\\indiaworks_story.py",
    "C:\\Projects\\IndiaWorks\\cron\\indiaworks_watchdog_controller.py",
    "C:\\Projects\\IndiaWorks\\cron\\run_hermes_story.py",
    "C:\\Projects\\IndiaWorks\\docs\\automation\\INDIAWORKS_CRON_RUNBOOK.md",
    "C:\\Projects\\IndiaWorks\\docs\\backlog\\IndiaWorks_Master_Backlog.csv",
    "C:\\Projects\\IndiaWorks\\docs\\sprints\\Sprint_00\\backlog.csv",
    "C:\\Projects\\IndiaWorks\\docs\\sprints\\Sprint_01\\backlog.csv",
    "C:\\Projects\\IndiaWorks\\docs\\sprints\\Sprint_02\\backlog.csv",
    "C:\\Projects\\IndiaWorks\\docs\\sprints\\Sprint_03\\backlog.csv",
    "C:\\Projects\\IndiaWorks\\docs\\sprints\\Sprint_04\\backlog.csv",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Api\\Program.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Domain\\E04\\OrganisationSubscription.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Domain\\E05\\JobLocation.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Domain\\E05\\JobPostingRole.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Infrastructure\\DependencyInjection.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Infrastructure\\Migrations\\AppDbContextModelSnapshot.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Infrastructure\\Persistence\\AppDbContext.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Infrastructure\\Persistence\\Configurations\\E05\\JobLocationConfiguration.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Infrastructure\\Persistence\\Configurations\\E05\\JobPostingRoleConfiguration.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Infrastructure\\Persistence\\Migrations\\20261007083655_CreateJobPostingAggregate.Designer.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Infrastructure\\Persistence\\Migrations\\20261007083655_CreateJobPostingAggregate.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Infrastructure\\Persistence\\Migrations\\20261007091147_IW8-081_JobPostingRole_JobLocation.Designer.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Infrastructure\\Persistence\\Migrations\\20261007091147_IW8-081_JobPostingRole_JobLocation.cs",
    "C:\\Projects\\IndiaWorks\\src\\web\\codegen.ts",
    "C:\\Projects\\IndiaWorks\\src\\web\\schema.graphql",
    "C:\\Projects\\IndiaWorks\\src\\web\\src\\app\\core\\graphql\\generated\\gql.ts",
    "C:\\Projects\\IndiaWorks\\src\\web\\src\\app\\core\\graphql\\generated\\graphql.ts",
    "C:\\Projects\\IndiaWorks\\src\\web\\src\\app\\features\\employer\\employer.routes.ts",
    "C:\\Projects\\IndiaWorks\\tests\\IndiaWorks.Application.Tests\\E04\\ImplementTests.cs"
  ],
  "verification": [
    "AC1: Entities created: JobPostingRole links JobPosting to Role, Specialisation, WorkContext; JobLocation links JobPosting to Geography with address details",
    "AC2: Factory methods validated: Create methods enforce required fields and return proper state",
    "AC3: No parallel concepts: Follows existing Entity/Configuration pattern like JobPosting",
    "AC4: Validation passed: dotnet build Release succeeded, migration generated and applicable",
    "AC5: No sensitive data: Entities contain only IDs and business fields, no secrets/logging"
  ],
  "known_gaps": [
    "DONE rejected: missing AC proof/explanation. AC1, AC2, AC3, AC4, AC5"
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
