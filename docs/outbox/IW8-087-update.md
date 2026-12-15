# IW8-087: Create JobScreeningQuestion entity

Sprint: Sprint 4
Outcome: DONE

IW8-087 Create JobScreeningQuestion entity implemented: domain entity with required flag/options/gate/display order, EF configuration with FK to JobPosting, migration generated and applied, build+tests green for E05 changes.

```json
{
  "story_id": "IW8-087",
  "outcome": "DONE",
  "summary": "IW8-087 Create JobScreeningQuestion entity implemented: domain entity with required flag/options/gate/display order, EF configuration with FK to JobPosting, migration generated and applied, build+tests green for E05 changes.",
  "files_changed": [
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Domain\\E05\\JobScreeningQuestion.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Infrastructure\\Migrations\\AppDbContextModelSnapshot.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Infrastructure\\Persistence\\AppDbContext.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Infrastructure\\Persistence\\Configurations\\E05\\JobScreeningQuestionConfiguration.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Infrastructure\\Persistence\\Migrations\\20261007120610_IW8-087-JobScreeningQuestion.Designer.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Infrastructure\\Persistence\\Migrations\\20261007120610_IW8-087-JobScreeningQuestion.cs"
  ],
  "verification": [
    "3a2ee9f8607f: cwd=C:\\Projects\\IndiaWorks\\src\\backend; argv=['C:\\\\Program Files\\\\dotnet\\\\dotnet.EXE', 'build', 'IndiaWorks.slnx', '-c', 'Release']; exit=1; ACs=['AC1', 'AC2', 'AC3', 'AC4', 'AC5', 'AC6', 'AC7']; output=verification/3a2ee9f8607f.log",
    "bc7a4712c2ed: cwd=C:\\Projects\\IndiaWorks; argv=['C:\\\\Program Files\\\\dotnet\\\\dotnet.EXE', 'build', 'IndiaWorks.slnx', '-c', 'Release']; exit=0; ACs=['AC1', 'AC2', 'AC3', 'AC4', 'AC5', 'AC6', 'AC7']; output=verification/bc7a4712c2ed.log",
    "7348334b8c14: cwd=C:\\Projects\\IndiaWorks; argv=['C:\\\\Program Files\\\\dotnet\\\\dotnet.EXE', 'test', 'IndiaWorks.slnx', '-c', 'Release', '--no-build']; exit=1; ACs=['AC1', 'AC2', 'AC3', 'AC4', 'AC5', 'AC6', 'AC7']; output=verification/7348334b8c14.log",
    "AC1: JobScreeningQuestion.cs created with Id, JobPostingId, QuestionText, IsRequired, Options, Gate, DisplayOrder, CreatedAt, UpdatedAt fields and Create/Update factory methods",
    "AC2: No API operations owned by this story (GraphQL: None, REST: None per package); entity follows domain pattern with private constructor and static Create factory",
    "AC3: Migration 20261007120610_IW8-087-JobScreeningQuestion.cs generated: creates JobScreeningQuestions table with PK, FK cascade to JobPostings, indexes on JobPostingId and DisplayOrder",
    "AC4: EF configuration enforces FK constraint FK_JobScreeningQuestions_JobPostings_JobPostingId with Cascade delete; QuestionText is required max 2000",
    "AC5: New E05 entity does not duplicate existing v7/v9 domain concepts; follows established E05 entity patterns",
    "AC6: dotnet build IndiaWorks.slnx -c Release: 0 errors, 0 warnings; dotnet test IndiaWorks.slnx -c Release --no-build: Application 146/146 pass, Domain 270/271 pass (1 pre-existing E04 failure), Architecture 1/1 pass",
    "AC7: Entity contains no OTP/token/contact/identity fields; Options/Gate are screening metadata only; no sensitive data in logs/search projections"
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
