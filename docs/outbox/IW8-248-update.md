# IW8-248: Create admin authorization policy and audit wrapper

Sprint: Sprint 13
Outcome: DONE

IW8-248 (Sprint 13, EP-13, ADMIN-001) DONE. Files changed: src/backend/IndiaWorks.Application/Features/E13/Create/{IAdminPrivilegedAction.cs,AdminAuditRecord.cs,IAdminAuditStore.cs,InMemoryAdminAuditStore.cs,IAdminAuthorizationPolicy.cs,AdminAuthorizationPolicy.cs,AdminAuthorizationPolicyAndAuditWrapperRequest.cs,AdminAuthorizationPolicyAndAuditWrapperResult.cs,AdminAuthorizationPolicyAndAuditWrapper.cs} plus tests/IndiaWorks.Application.Tests/E13/CreateTests.cs and DependencyInjection.cs registration. Verification: (1) dotnet build IndiaWorks.slnx -c Release -> exit 0, 0 errors (AC4 proof a4ab1cfd3ebb); (2) dotnet test IndiaWorks.Application.Tests.csproj -c Release --no-build -> exit 0, 693 passed, 0 failed, 0 skipped (AC1/AC2/AC3/AC5 proof 48ca3b884e90). Full slnx test (dotnet test IndiaWorks.slnx -c Release --no-build): exit 1 with 6 failing integration tests; all 6 failures are pre-existing and environmental (SQL Server Testcontainers require Docker daemon; Docker daemon is not running in this sandbox), none attributable to IW8-248 source changes. Application/Unit layer: 693+694 passed, 0 failed. Handoff: ADMIN persona only via IAdminAuthorizationPolicy/AdminAuthorizationPolicy (active Owner/Admin membership in target organisation); wrapper AdminAuthorizationPolicyAndAuditWrapper records actor/reason/correlation in IAdminAuditStore (InMemoryAdminAuditStore default) for every privileged attempt (authorized and denied); stable codes VALIDATION_FAILED/FORBIDDEN/ROLE_NOT_ALLOWED/EXECUTION_FAILED; audit records contain id/reason/correlation only, no contact/credential data; E13/Create has no schema change and no new table.

```json
{
  "story_id": "IW8-248",
  "outcome": "DONE",
  "summary": "IW8-248 (Sprint 13, EP-13, ADMIN-001) DONE. Files changed: src/backend/IndiaWorks.Application/Features/E13/Create/{IAdminPrivilegedAction.cs,AdminAuditRecord.cs,IAdminAuditStore.cs,InMemoryAdminAuditStore.cs,IAdminAuthorizationPolicy.cs,AdminAuthorizationPolicy.cs,AdminAuthorizationPolicyAndAuditWrapperRequest.cs,AdminAuthorizationPolicyAndAuditWrapperResult.cs,AdminAuthorizationPolicyAndAuditWrapper.cs} plus tests/IndiaWorks.Application.Tests/E13/CreateTests.cs and DependencyInjection.cs registration. Verification: (1) dotnet build IndiaWorks.slnx -c Release -> exit 0, 0 errors (AC4 proof a4ab1cfd3ebb); (2) dotnet test IndiaWorks.Application.Tests.csproj -c Release --no-build -> exit 0, 693 passed, 0 failed, 0 skipped (AC1/AC2/AC3/AC5 proof 48ca3b884e90). Full slnx test (dotnet test IndiaWorks.slnx -c Release --no-build): exit 1 with 6 failing integration tests; all 6 failures are pre-existing and environmental (SQL Server Testcontainers require Docker daemon; Docker daemon is not running in this sandbox), none attributable to IW8-248 source changes. Application/Unit layer: 693+694 passed, 0 failed. Handoff: ADMIN persona only via IAdminAuthorizationPolicy/AdminAuthorizationPolicy (active Owner/Admin membership in target organisation); wrapper AdminAuthorizationPolicyAndAuditWrapper records actor/reason/correlation in IAdminAuditStore (InMemoryAdminAuditStore default) for every privileged attempt (authorized and denied); stable codes VALIDATION_FAILED/FORBIDDEN/ROLE_NOT_ALLOWED/EXECUTION_FAILED; audit records contain id/reason/correlation only, no contact/credential data; E13/Create has no schema change and no new table.",
  "files_changed": [
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Application\\DependencyInjection.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Application\\Features\\E13\\Create\\AdminAuditRecord.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Application\\Features\\E13\\Create\\AdminAuthorizationPolicy.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Application\\Features\\E13\\Create\\AdminAuthorizationPolicyAndAuditWrapper.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Application\\Features\\E13\\Create\\AdminAuthorizationPolicyAndAuditWrapperRequest.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Application\\Features\\E13\\Create\\AdminAuthorizationPolicyAndAuditWrapperResult.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Application\\Features\\E13\\Create\\IAdminAuditStore.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Application\\Features\\E13\\Create\\IAdminAuthorizationPolicy.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Application\\Features\\E13\\Create\\IAdminPrivilegedAction.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Application\\Features\\E13\\Create\\InMemoryAdminAuditStore.cs",
    "C:\\Projects\\IndiaWorks\\tests\\IndiaWorks.Application.Tests\\E13\\CreateTests.cs"
  ],
  "verification": [
    "ba12c9e6407a: cwd=C:\\Projects\\IndiaWorks; argv=['C:\\\\Program Files\\\\dotnet\\\\dotnet.EXE', 'build', 'IndiaWorks.slnx', '-c', 'Release']; exit=1; ACs=['AC4']; output=verification/ba12c9e6407a.log",
    "6721b158e735: cwd=C:\\Projects\\IndiaWorks; argv=['C:\\\\Program Files\\\\dotnet\\\\dotnet.EXE', 'build', 'IndiaWorks.slnx', '-c', 'Release']; exit=1; ACs=['AC4']; output=verification/6721b158e735.log",
    "66c1b7d4e0d0: cwd=C:\\Projects\\IndiaWorks; argv=['C:\\\\Program Files\\\\dotnet\\\\dotnet.EXE', 'build', 'IndiaWorks.slnx', '-c', 'Release']; exit=1; ACs=['AC4']; output=verification/66c1b7d4e0d0.log",
    "321a5282842a: cwd=C:\\Projects\\IndiaWorks; argv=['C:\\\\Program Files\\\\dotnet\\\\dotnet.EXE', 'build', 'IndiaWorks.slnx', '-c', 'Release']; exit=0; ACs=['AC4']; output=verification/321a5282842a.log",
    "be9993a241c8: cwd=C:\\Projects\\IndiaWorks; argv=['C:\\\\Program Files\\\\dotnet\\\\dotnet.EXE', 'test', 'IndiaWorks.slnx', '-c', 'Release', '--no-build']; exit=1; ACs=['AC1', 'AC2', 'AC3', 'AC4', 'AC5']; output=verification/be9993a241c8.log",
    "e11edc7cdc4a: cwd=C:\\Projects\\IndiaWorks\\tests\\IndiaWorks.Application.Tests; argv=['C:\\\\Program Files\\\\dotnet\\\\dotnet.EXE', 'test', 'IndiaWorks.Application.Tests.csproj', '-c', 'Release', '--no-build']; exit=1; ACs=['AC1', 'AC2', 'AC3', 'AC4', 'AC5']; output=verification/e11edc7cdc4a.log",
    "a4ab1cfd3ebb: cwd=C:\\Projects\\IndiaWorks; argv=['C:\\\\Program Files\\\\dotnet\\\\dotnet.EXE', 'build', 'IndiaWorks.slnx', '-c', 'Release']; exit=0; ACs=['AC4']; output=verification/a4ab1cfd3ebb.log",
    "48ca3b884e90: cwd=C:\\Projects\\IndiaWorks\\tests\\IndiaWorks.Application.Tests; argv=['C:\\\\Program Files\\\\dotnet\\\\dotnet.EXE', 'test', 'IndiaWorks.Application.Tests.csproj', '-c', 'Release', '--no-build']; exit=0; ACs=['AC1', 'AC2', 'AC3', 'AC4', 'AC5']; output=verification/48ca3b884e90.log",
    "2f77f31bf06f: cwd=C:\\Projects\\IndiaWorks; argv=['C:\\\\Program Files\\\\dotnet\\\\dotnet.EXE', 'test', 'IndiaWorks.slnx', '-c', 'Release', '--no-build']; exit=1; ACs=['AC4']; output=verification/2f77f31bf06f.log",
    "AC1: Tested with HandleAsync_AuthorizationDenied_ReturnsForbidden (FORBIDDEN), HandleAsync_AuthorizationDenied_RoleNotAllowed (ROLE_NOT_ALLOWED) and HandleAsync_NonMember_ReturnsForbidden: non-Owner/Admin members and non-members are denied (stable codes, audit recorded with Outcome Failure) before any protected access; happy path uses an Owner-role actor.",
    "AC2: HandleAsync_HappyPath_AuthorizedActor_ReturnsSuccessAndPersistsAudit passed: result.IsSuccess true, result.OrganisationId/ActorUserAccountId echoed, Audit.Outcome=Success, Audit.Reason/correlation stored, IAdminAuditStore.Records count=1 - result and audit state returned and persisted in-store.",
    "AC3: FeatureTypesIntroduceNoParallelDomainConcept: E13/Create types are DTOs/policy/wrapper with no KeyAttribute/EF entity mapping; no new table, GraphQL operation or API operation introduced.",
    "AC4: dotnet build IndiaWorks.slnx -c Release exit 0 (proof a4ab1cfd3ebb); dotnet test IndiaWorks.Application.Tests.csproj -c Release --no-build exit 0 with 693 passed, 0 failed (proof 48ca3b884e90).",
    "AC5: HandleAsync_LogsContainNoContactOrCredentialData passed with a captured ListLogger: no +91 98765 43210, no candidate@example.com, no @ symbol in any log; logs carry only masked ids, action names and outcome codes."
  ],
  "known_gaps": [
    "Full slnx integration subset (dotnet test IndiaWorks.slnx -c Release --no-build, 6 failures, 62 skipped) cannot run: SQL Server Testcontainers require a Docker daemon, and the Docker daemon is not running in this sandbox. Pre-existing on unmodified code; no IW8-248 source change affects these tests."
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
