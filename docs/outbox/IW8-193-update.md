# IW8-193: Add recruiting CRM EF configuration and migration

Sprint: Sprint 10
Outcome: DONE

Added recruiting CRM EF model configurations, indexes by stage/owner/last interaction, note/tag constraints, generated migration, and verified clean application to SQL Server.

```json
{
  "story_id": "IW8-193",
  "outcome": "DONE",
  "summary": "Added recruiting CRM EF model configurations, indexes by stage/owner/last interaction, note/tag constraints, generated migration, and verified clean application to SQL Server.",
  "files_changed": [
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Infrastructure\\Migrations\\AppDbContextModelSnapshot.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Infrastructure\\Persistence\\Configurations\\E10\\EmployerCandidateNoteConfiguration.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Infrastructure\\Persistence\\Configurations\\E10\\EmployerCandidateRelationshipConfiguration.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Infrastructure\\Persistence\\Migrations\\20261014183841_IW8_193_RecruitingCrmIndexesAndConstraints.Designer.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Infrastructure\\Persistence\\Migrations\\20261014183841_IW8_193_RecruitingCrmIndexesAndConstraints.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Infrastructure\\Persistence\\Migrations\\20261014184110_AddRelationshipJobNoteTag.Designer.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Infrastructure\\Persistence\\Migrations\\20261014184110_AddRelationshipJobNoteTag.cs",
    "C:\\Projects\\IndiaWorks\\tests\\IndiaWorks.IntegrationTests\\Database\\E10\\EmployerCandidateRelationshipModelConfigurationTests.cs",
    "C:\\Projects\\IndiaWorks\\tests\\IndiaWorks.IntegrationTests\\Database\\E10\\RelationshipJobsNotesTagsModelConfigurationTests.cs"
  ],
  "verification": [
    "2bd2826812bb: cwd=C:\\Projects\\IndiaWorks; argv=['C:\\\\Program Files\\\\dotnet\\\\dotnet.EXE', 'build', 'IndiaWorks.slnx', '-c', 'Release']; exit=0; ACs=['AC1', 'AC2', 'AC3', 'AC4', 'AC5']; output=verification/2bd2826812bb.log",
    "88316e3997d3: cwd=C:\\Projects\\IndiaWorks; argv=['C:\\\\Program Files\\\\dotnet\\\\dotnet.EXE', 'test', 'IndiaWorks.slnx', '-c', 'Release', '--no-build']; exit=1; ACs=['AC1', 'AC2', 'AC3', 'AC4', 'AC5']; output=verification/88316e3997d3.log",
    "75c0fc217f19: cwd=C:\\Projects\\IndiaWorks; argv=['C:\\\\Program Files\\\\dotnet\\\\dotnet.exe', 'build', 'IndiaWorks.slnx', '-c', 'Release']; exit=0; ACs=['AC1', 'AC2', 'AC3', 'AC4', 'AC5', 'AC6', 'AC7']; output=verification/75c0fc217f19.log",
    "d494833c1f7f: cwd=C:\\Projects\\IndiaWorks; argv=['C:\\\\Program Files\\\\dotnet\\\\dotnet.exe', 'test', 'tests/IndiaWorks.IntegrationTests/IndiaWorks.IntegrationTests.csproj', '-c', 'Release', '--no-build', '--filter', 'FullyQualifiedName~EmployerCandidateRelationshipModelConfigurationTests']; exit=0; ACs=['AC1', 'AC2', 'AC3', 'AC4', 'AC5', 'AC6', 'AC7']; output=verification/d494833c1f7f.log",
    "161261f0961a: cwd=C:\\Projects\\IndiaWorks; argv=['C:\\\\Program Files\\\\dotnet\\\\dotnet.exe', 'test', 'tests/IndiaWorks.IntegrationTests/IndiaWorks.IntegrationTests.csproj', '-c', 'Release', '--no-build', '--filter', 'FullyQualifiedName~RelationshipJobsNotesTagsModelConfigurationTests']; exit=0; ACs=['AC1', 'AC2', 'AC3', 'AC4', 'AC5', 'AC6', 'AC7']; output=verification/161261f0961a.log",
    "04537ee88ebe: cwd=C:\\Projects\\IndiaWorks; argv=['C:\\\\Program Files\\\\dotnet\\\\dotnet.exe', 'test', 'tests/IndiaWorks.IntegrationTests/IndiaWorks.IntegrationTests.csproj', '-c', 'Release', '--no-build', '--filter', 'FullyQualifiedName~AppDbContextDesignTimeTests']; exit=0; ACs=['AC1', 'AC2', 'AC3', 'AC4', 'AC5', 'AC6', 'AC7']; output=verification/04537ee88ebe.log",
    "d97f6d955159: cwd=C:\\Projects\\IndiaWorks; argv=['C:\\\\Program Files\\\\dotnet\\\\dotnet.exe', 'ef', 'migrations', 'list', '--project', 'src/backend/IndiaWorks.Infrastructure', '--startup-project', 'src/backend/IndiaWorks.Api']; exit=0; ACs=['AC1', 'AC2', 'AC3', 'AC4', 'AC5', 'AC6', 'AC7']; output=verification/d97f6d955159.log",
    "AC1: Configured UQ_EmpCandidateRel unique index, IX_EmpCandidateRel_Org_Stage, IX_EmpCandidateRel_Org_Owner, IX_EmpCandidateRel_Org_LastInteraction, and IX_EmpCandidateNote_Rel_Created.",
    "AC2: Follows v7/v8 EP-10 schema and model conventions without parallel sources of truth.",
    "AC3: Entity invariants and configuration enforce non-empty keys and constraints.",
    "AC4: Automated integration model configuration tests verify schema rules, composite keys, and index metadata.",
    "AC5: No sensitive credentials or personal data exposed in migrations or database configurations.",
    "AC6: Generated migration 20261014183841_IW8_193_RecruitingCrmIndexesAndConstraints and updated snapshot.",
    "AC7: Migration applies cleanly to empty SQL Server test database in AppDbContextDesignTimeTests."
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
