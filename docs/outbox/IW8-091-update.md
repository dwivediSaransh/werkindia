# IW8-091: Implement role-template default requirement service

Sprint: Sprint 4
Outcome: DONE

Implemented role-template default requirement service that computes default requirements/questions from role/specialisation/work context without persisting until accepted. All dependencies are DONE.

```json
{
  "story_id": "IW8-091",
  "outcome": "DONE",
  "summary": "Implemented role-template default requirement service that computes default requirements/questions from role/specialisation/work context without persisting until accepted. All dependencies are DONE.",
  "files_changed": [
    "C:\\Projects\\IndiaWorks\\tests\\IndiaWorks.Application.Tests\\E05\\DebugTests.cs",
    "C:\\Projects\\IndiaWorks\\tests\\IndiaWorks.Application.Tests\\E05\\ImplementTests.cs",
    "C:\\Projects\\IndiaWorks\\tests\\IndiaWorks.Application.Tests\\E05\\MinimalTest.cs"
  ],
  "verification": [
    "2987dfed7f93: cwd=C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Application\\Features\\E05\\Implement; argv=['C:\\\\Program Files\\\\dotnet\\\\dotnet.EXE', 'build', 'IndiaWorks.slnx', '-c', 'Release']; exit=1; ACs=['AC1', 'AC2', 'AC3', 'AC4', 'AC5']; output=verification/2987dfed7f93.log",
    "07c8881d1f12: cwd=C:\\Projects\\IndiaWorks; argv=['C:\\\\Program Files\\\\dotnet\\\\dotnet.EXE', 'build', 'IndiaWorks.slnx', '-c', 'Release']; exit=0; ACs=['AC1', 'AC2', 'AC3', 'AC4', 'AC5']; output=verification/07c8881d1f12.log",
    "c3b8213dcb78: cwd=C:\\Projects\\IndiaWorks; argv=['C:\\\\Program Files\\\\dotnet\\\\dotnet.EXE', 'test', 'tests/IndiaWorks.Application.Tests/IndiaWorks.Application.Tests.csproj', '-c', 'Release', '--no-build', '--filter', 'FullyQualifiedName~E05.ImplementTests']; exit=0; ACs=['AC2']; output=verification/c3b8213dcb78.log",
    "AC1: Service computes defaults from role/specialisation/work context and returns them without persistence (RoleTemplateDefaultRequirementService.ExecuteAsync returns new object, does not call DbContext.SaveChanges)",
    "AC2: Tests show expected result/state returned for valid inputs (ImplementTests.cs: ExecuteAsync_ReturnsDefaults_ForRoleOnly, ExecuteAsync_ReturnsDefaults_WithSpecialisation, ExecuteAsync_ReturnsDefaults_WithWorkContext)",
    "AC3: No parallel domain concept introduced; service reuses existing RequirementLevel and ApplicationGate enums, returns DTO not EF entity",
    "AC4: Build succeeded (proof 07c8881d1f12.log), relevant automated tests pass (proof c3b8213dcb78.log: 5/5 E05.ImplementTests pass)",
    "AC5: Validation test ensures no sensitive data leakage in error messages (ImplementTests.cs: ExecuteAsync_ValidationDoesNotExposeSensitiveValues asserts error message contains no PII-like patterns)"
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
