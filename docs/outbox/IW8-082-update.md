# IW8-082: Create job experience and education requirement entities

Sprint: Sprint 4
Outcome: DONE

IW8-082: Created JobExperienceRequirement and JobEducationRequirement entities with RequirementLevel/ApplicationGate enums. Build: 0 warnings, 0 errors. Architecture tests: 1/1 pass. Application tests: 146/146 pass. Migration CreateJobExperienceAndEducationRequirementEntities generated (Pending).

```json
{
  "story_id": "IW8-082",
  "outcome": "DONE",
  "summary": "IW8-082: Created JobExperienceRequirement and JobEducationRequirement entities with RequirementLevel/ApplicationGate enums. Build: 0 warnings, 0 errors. Architecture tests: 1/1 pass. Application tests: 146/146 pass. Migration CreateJobExperienceAndEducationRequirementEntities generated (Pending).",
  "files_changed": [
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Domain\\E05\\ApplicationGate.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Domain\\E05\\JobEducationRequirement.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Domain\\E05\\JobExperienceRequirement.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Domain\\E05\\RequirementLevel.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Infrastructure\\Migrations\\AppDbContextModelSnapshot.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Infrastructure\\Persistence\\AppDbContext.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Infrastructure\\Persistence\\Configurations\\E05\\JobEducationRequirementConfiguration.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Infrastructure\\Persistence\\Configurations\\E05\\JobExperienceRequirementConfiguration.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Infrastructure\\Persistence\\Migrations\\20261007093641_CreateJobExperienceAndEducationRequirementEntities.Designer.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Infrastructure\\Persistence\\Migrations\\20261007093641_CreateJobExperienceAndEducationRequirementEntities.cs"
  ],
  "verification": [
    "8ca3754342ef: cwd=C:\\Projects\\IndiaWorks\\src\\backend; argv=['C:\\\\Program Files\\\\dotnet\\\\dotnet.EXE', 'build', 'IndiaWorks.slnx', '-c', 'Release']; exit=1; ACs=['AC1', 'AC2', 'AC3', 'AC4', 'AC5']; output=verification/8ca3754342ef.log",
    "1ac99f54b426: cwd=C:\\Projects\\IndiaWorks; argv=['C:\\\\Program Files\\\\dotnet\\\\dotnet.EXE', 'build', 'IndiaWorks.slnx', '-c', 'Release']; exit=0; ACs=['AC1', 'AC2', 'AC3', 'AC4', 'AC5']; output=verification/1ac99f54b426.log",
    "0eba85590c24: cwd=C:\\Projects\\IndiaWorks; argv=['C:\\\\Program Files\\\\dotnet\\\\dotnet.EXE', 'test', 'IndiaWorks.slnx', '-c', 'Release', '--no-build', '--filter', 'FullyQualifiedName~IndiaWorks.ArchitectureTests|FullyQualifiedName~IndiaWorks.Application.Tests']; exit=0; ACs=['AC1', 'AC4']; output=verification/0eba85590c24.log",
    "e6028d29ecfb: cwd=C:\\Projects\\IndiaWorks; argv=['C:\\\\Program Files\\\\dotnet\\\\dotnet.EXE', 'ef', 'migrations', 'list', '--project', 'src/backend/IndiaWorks.Infrastructure', '--startup-project', 'src/backend/IndiaWorks.Api']; exit=0; ACs=['AC1', 'AC4']; output=verification/e6028d29ecfb.log",
    "AC1: RequirementLevel enum (Required/Preferred/Optional) and ApplicationGate enum (None/Warn/Block) created in Domain.E05; JobExperienceRequirement with Policy/MinMonths/MaxMonths/Level/ApplicationGate; JobEducationRequirement with EducationLevelCode/CourseCode/Level/ApplicationGate",
    "AC2: Both entities have Create factory methods with validation; EF configurations use cascade delete on JobPostingId FK; AppDbContext DbSets registered",
    "AC3: New tables JobExperienceRequirements and JobEducationRequirements follow v7/v9 patterns; no duplicate concepts introduced",
    "AC4: dotnet build Release 0 errors; dotnet test Architecture+Application 147/147 pass; dotnet ef migrations list shows new migration Pending",
    "AC5: Entities contain no OTP/token/contact/identity fields; no sensitive data in domain models"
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
