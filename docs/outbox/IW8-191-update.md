# IW8-191: Create EmployerCandidateRelationship entity

Sprint: Sprint 10
Outcome: DONE

Implemented EmployerCandidateRelationship domain entity, EF Core model configuration, migration, unit tests, and integration database model and migration tests.

```json
{
  "story_id": "IW8-191",
  "outcome": "DONE",
  "summary": "Implemented EmployerCandidateRelationship domain entity, EF Core model configuration, migration, unit tests, and integration database model and migration tests.",
  "files_changed": [
    "C:\\Projects\\IndiaWorks\\tests\\IndiaWorks.IntegrationTests\\Database\\E00\\AppDbContextDesignTimeTests.cs",
    "C:\\Projects\\IndiaWorks\\tests\\IndiaWorks.IntegrationTests\\Database\\E10\\EmployerCandidateRelationshipModelConfigurationTests.cs"
  ],
  "verification": [
    "72d3a28770da: cwd=C:\\Projects\\IndiaWorks; argv=['C:\\\\Program Files\\\\dotnet\\\\dotnet.exe', 'build', 'IndiaWorks.slnx', '-c', 'Release']; exit=0; ACs=['AC1', 'AC2', 'AC3', 'AC4', 'AC5', 'AC6', 'AC7']; output=verification/72d3a28770da.log",
    "ae2181c7162d: cwd=C:\\Projects\\IndiaWorks; argv=['C:\\\\Program Files\\\\dotnet\\\\dotnet.exe', 'test', 'tests/IndiaWorks.Domain.Tests/IndiaWorks.Domain.Tests.csproj', '-c', 'Release', '--no-build', '--filter', 'FullyQualifiedName~EmployerCandidateRelationshipTests']; exit=0; ACs=['AC1', 'AC2', 'AC3', 'AC4', 'AC5', 'AC6', 'AC7']; output=verification/ae2181c7162d.log",
    "2386c6bd4cad: cwd=C:\\Projects\\IndiaWorks; argv=['C:\\\\Program Files\\\\dotnet\\\\dotnet.EXE', 'build', 'IndiaWorks.slnx', '-c', 'Release']; exit=0; ACs=['AC1', 'AC2', 'AC3', 'AC4', 'AC5', 'AC6', 'AC7']; output=verification/2386c6bd4cad.log",
    "acd96d262839: cwd=C:\\Projects\\IndiaWorks; argv=['C:\\\\Program Files\\\\dotnet\\\\dotnet.exe', 'test', 'tests/IndiaWorks.IntegrationTests/IndiaWorks.IntegrationTests.csproj', '-c', 'Release', '--filter', 'FullyQualifiedName~EmployerCandidateRelationshipModelConfigurationTests']; exit=0; ACs=['AC1', 'AC2', 'AC3', 'AC4', 'AC5', 'AC6', 'AC7']; output=verification/acd96d262839.log",
    "0b6849f60149: cwd=C:\\Projects\\IndiaWorks; argv=['C:\\\\Program Files\\\\dotnet\\\\dotnet.EXE', 'test', 'IndiaWorks.slnx', '-c', 'Release', '--no-build']; exit=0; ACs=['AC1', 'AC2', 'AC3', 'AC4', 'AC5', 'AC6', 'AC7']; output=verification/0b6849f60149.log",
    "f20749627f03: cwd=C:\\Projects\\IndiaWorks; argv=['C:\\\\Program Files\\\\dotnet\\\\dotnet.exe', 'test', 'tests/IndiaWorks.IntegrationTests/IndiaWorks.IntegrationTests.csproj', '-c', 'Release', '--no-build', '--filter', 'FullyQualifiedName~AppDbContextDesignTimeTests']; exit=1; ACs=['AC1', 'AC2', 'AC3', 'AC4', 'AC5', 'AC6', 'AC7']; output=verification/f20749627f03.log",
    "3f6c6a4bf416: cwd=C:\\Projects\\IndiaWorks; argv=['C:\\\\Program Files\\\\dotnet\\\\dotnet.EXE', 'ef', 'migrations', 'list', '--project', 'src/backend/IndiaWorks.Infrastructure', '--startup-project', 'src/backend/IndiaWorks.Api']; exit=0; ACs=['AC1', 'AC2', 'AC3', 'AC4', 'AC5', 'AC6', 'AC7']; output=verification/3f6c6a4bf416.log",
    "3cd6d6d5b112: cwd=C:\\Projects\\IndiaWorks; argv=['C:\\\\Program Files\\\\dotnet\\\\dotnet.exe', 'ef', 'migrations', 'list', '--project', 'src/backend/IndiaWorks.Infrastructure', '--startup-project', 'src/backend/IndiaWorks.Api']; exit=0; ACs=['AC1', 'AC2', 'AC3', 'AC4', 'AC5', 'AC6', 'AC7']; output=verification/3cd6d6d5b112.log",
    "d327023485c6: cwd=C:\\Projects\\IndiaWorks; argv=['C:\\\\Program Files\\\\dotnet\\\\dotnet.EXE', 'ef', 'database', 'update', '--project', 'src/backend/IndiaWorks.Infrastructure', '--startup-project', 'src/backend/IndiaWorks.Api']; exit=0; ACs=['AC3', 'AC4']; output=verification/d327023485c6.log",
    "518eeca6c923: cwd=C:\\Projects\\IndiaWorks; argv=['C:\\\\Program Files\\\\dotnet\\\\dotnet.exe', 'test', 'tests/IndiaWorks.IntegrationTests/IndiaWorks.IntegrationTests.csproj', '-c', 'Release', '--filter', 'FullyQualifiedName~AppDbContextDesignTimeTests']; exit=0; ACs=['AC1', 'AC2', 'AC3', 'AC4', 'AC5', 'AC6', 'AC7']; output=verification/518eeca6c923.log",
    "AC1: EmployerCandidateRelationship aggregate created with stage, source, owner, interaction timestamps, do-not-contact flag, and blocking controls.",
    "AC2: Follows EP-10 domain and persistence architecture using AppDbContext and existing organisation/candidate foreign key relationships.",
    "AC3: Entity enforces domain invariants throwing ArgumentException/InvalidOperationException on invalid transitions and assignments.",
    "AC4: Automated unit tests in EmployerCandidateRelationshipTests cover happy path stage transitions, ownership assignments, interactions, and blocked state invariants.",
    "AC5: No sensitive credentials or personal tokens logged or exposed in relationship aggregate.",
    "AC6: EmployerCandidateRelationshipConfiguration provides explicit table schema, max lengths, indexes (UQ_EmpCandidateRel, IX_EmpCandidateRel_Org_Stage), and generated migration 20261014181506_IW8_191_EmployerCandidateRelationship.",
    "AC7: Migration applies cleanly to empty SQL Server test database in AppDbContextDesignTimeTests and EF model matches schema."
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
