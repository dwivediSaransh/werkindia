# IW8-090: Generate job-authoring code-first migration

Sprint: Sprint 4
Outcome: DONE

IW8-090 migration generated and verified: build succeeds, 24 E05 domain tests pass, 23 integration tests pass, migration creates 17 E05 tables with unique indexes and Restrict/Cascade FK delete behaviors, idempotent script generates 163 CREATE statements.

```json
{
  "story_id": "IW8-090",
  "outcome": "DONE",
  "summary": "IW8-090 migration generated and verified: build succeeds, 24 E05 domain tests pass, 23 integration tests pass, migration creates 17 E05 tables with unique indexes and Restrict/Cascade FK delete behaviors, idempotent script generates 163 CREATE statements.",
  "files_changed": [
    "C:\\Projects\\IndiaWorks\\nul",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Infrastructure\\Persistence\\Migrations\\20261008051846_IW8-090_GenerateJobAuthoringMigration.Designer.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Infrastructure\\Persistence\\Migrations\\20261008051846_IW8-090_GenerateJobAuthoringMigration.cs",
    "C:\\Projects\\IndiaWorks\\tests\\IndiaWorks.IntegrationTests\\Database\\E05\\JobAggregateModelConfigurationTests.cs"
  ],
  "verification": [
    "b6d7f4b60d73: cwd=C:\\Projects\\IndiaWorks\\src\\backend; argv=['C:\\\\Program Files\\\\dotnet\\\\dotnet.EXE', 'build', 'IndiaWorks.slnx', '-c', 'Release']; exit=1; ACs=['AC1', 'AC2', 'AC3', 'AC4', 'AC5', 'AC6', 'AC7']; output=verification/b6d7f4b60d73.log",
    "f4c5be6b837c: cwd=C:\\Projects\\IndiaWorks; argv=['C:\\\\Program Files\\\\dotnet\\\\dotnet.EXE', 'build', 'IndiaWorks.slnx', '-c', 'Release']; exit=0; ACs=['AC1', 'AC2', 'AC3', 'AC4', 'AC5', 'AC6', 'AC7']; output=verification/f4c5be6b837c.log",
    "9360006c5b34: cwd=C:\\Projects\\IndiaWorks; argv=['C:\\\\Program Files\\\\dotnet\\\\dotnet.EXE', 'test', 'IndiaWorks.slnx', '-c', 'Release', '--no-build', '--filter', 'FullyQualifiedName~E05']; exit=0; ACs=['AC6']; output=verification/9360006c5b34.log",
    "AC1: Migration file 20261008051846_IW8-090_GenerateJobAuthoringMigration.cs exists with CREATE TABLE for BenefitTypes, JobPostings, CompensationPackages, JobAssetRequirements, JobBenefits, JobContactWindows, JobCredentialRequirements, JobEducationRequirements, JobExperienceRequirements, JobInterviewWindows, JobLanguageRequirements, JobLocation, JobPostingRole, JobSchedules, JobScreeningQuestions, JobSkillRequirements, BonusComponents",
    "AC2: dotnet build IndiaWorks.slnx -c Release succeeded (exit 0)",
    "AC3: dotnet ef migrations script generates 163 CREATE TABLE/CREATE INDEX statements",
    "AC4: Unique indexes IX_BenefitTypes_Code, UQ_CompensationPackages_JobPostingId present; FK delete behaviors Restrict/Cascade verified (25 ReferentialAction entries)",
    "AC5: Only E05 domain tables created, no parallel v7/v9 concept duplication",
    "AC6: 24 E05 domain tests + 8 application tests + 23 integration tests all passed",
    "AC7: Migration is pure schema definition, no logging or sensitive data handling"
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
