# IW8-220: Create CandidateContactReveal entity and access service

Sprint: Sprint 11
Outcome: DONE

Implemented CandidateContactReveal entity, CandidateContactRevealAccessService, CandidateContactRevealConfiguration, EfCandidateContactRevealRepository, AppDbContext.CandidateContactReveals DbSet, EF migration 20261015151214_IW8_220_CandidateContactReveal, and unit/SQL Server integration tests.

```json
{
  "story_id": "IW8-220",
  "outcome": "DONE",
  "summary": "Implemented CandidateContactReveal entity, CandidateContactRevealAccessService, CandidateContactRevealConfiguration, EfCandidateContactRevealRepository, AppDbContext.CandidateContactReveals DbSet, EF migration 20261015151214_IW8_220_CandidateContactReveal, and unit/SQL Server integration tests.",
  "files_changed": [
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Domain\\E11\\CandidateContactReveal.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Infrastructure\\Migrations\\AppDbContextModelSnapshot.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Infrastructure\\Persistence\\AppDbContext.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Infrastructure\\Persistence\\Configurations\\E11\\CandidateContactRevealConfiguration.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Infrastructure\\Persistence\\Migrations\\20261015151214_IW8_220_CandidateContactReveal.Designer.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Infrastructure\\Persistence\\Migrations\\20261015151214_IW8_220_CandidateContactReveal.cs",
    "C:\\Projects\\IndiaWorks\\tests\\IndiaWorks.Domain.Tests\\E11\\CandidateContactRevealTests.cs",
    "C:\\Projects\\IndiaWorks\\tests\\IndiaWorks.IntegrationTests\\Database\\E11\\CandidateContactRevealModelConfigurationTests.cs"
  ],
  "verification": [
    "5bc0c5f35b0a: cwd=C:\\Projects\\IndiaWorks; argv=['C:\\\\Program Files\\\\dotnet\\\\dotnet.EXE', 'test', 'tests/IndiaWorks.Domain.Tests/IndiaWorks.Domain.Tests.csproj', '-c', 'Release', '--filter', 'FullyQualifiedName~CandidateContactRevealTests']; exit=0; ACs=['AC1', 'AC2']; output=verification/5bc0c5f35b0a.log",
    "f7f930986d9e: cwd=C:\\Projects\\IndiaWorks; argv=['C:\\\\Program Files\\\\dotnet\\\\dotnet.EXE', 'test', 'tests/IndiaWorks.Domain.Tests/IndiaWorks.Domain.Tests.csproj', '-c', 'Release', '--filter', 'FullyQualifiedName~CandidateContactRevealTests']; exit=0; ACs=['AC1', 'AC2', 'AC5', 'AC7']; output=verification/f7f930986d9e.log",
    "050bf36a416a: cwd=C:\\Projects\\IndiaWorks; argv=['C:\\\\Program Files\\\\dotnet\\\\dotnet.EXE', 'test', 'tests/IndiaWorks.IntegrationTests/IndiaWorks.IntegrationTests.csproj', '-c', 'Release', '--filter', 'FullyQualifiedName~CandidateContactRevealModelConfigurationTests']; exit=0; ACs=['AC1', 'AC2', 'AC3', 'AC4', 'AC5', 'AC7']; output=verification/050bf36a416a.log",
    "02fd9435b2d3: cwd=C:\\Projects\\IndiaWorks; argv=['C:\\\\Program Files\\\\dotnet\\\\dotnet.EXE', 'build', 'IndiaWorks.slnx', '-c', 'Release']; exit=0; ACs=['AC1', 'AC2', 'AC3', 'AC4', 'AC5', 'AC6', 'AC7']; output=verification/02fd9435b2d3.log",
    "d9ed1a4f933c: cwd=C:\\Projects\\IndiaWorks; argv=['C:\\\\Program Files\\\\dotnet\\\\dotnet.EXE', 'ef', 'migrations', 'list', '--project', 'src/backend/IndiaWorks.Infrastructure', '--startup-project', 'src/backend/IndiaWorks.Api']; exit=0; ACs=['AC3', 'AC6']; output=verification/d9ed1a4f933c.log",
    "21ac66bad204: cwd=C:\\Projects\\IndiaWorks; argv=['C:\\\\Program Files\\\\dotnet\\\\dotnet.EXE', 'ef', 'database', 'update', '--project', 'src/backend/IndiaWorks.Infrastructure', '--startup-project', 'src/backend/IndiaWorks.Api']; exit=0; ACs=['AC3', 'AC6']; output=verification/21ac66bad204.log",
    "8ea41416068a: cwd=C:\\Projects\\IndiaWorks; argv=['C:\\\\Program Files\\\\dotnet\\\\dotnet.EXE', 'ef', 'migrations', 'list', '--project', 'src/backend/IndiaWorks.Infrastructure', '--startup-project', 'src/backend/IndiaWorks.Api']; exit=0; ACs=['AC3', 'AC6']; output=verification/8ea41416068a.log",
    "0b302b5dbe52: cwd=C:\\Projects\\IndiaWorks; argv=['C:\\\\Program Files\\\\dotnet\\\\dotnet.EXE', 'build', 'IndiaWorks.slnx', '-c', 'Release']; exit=0; ACs=['AC1', 'AC2', 'AC3', 'AC4', 'AC5', 'AC6', 'AC7']; output=verification/0b302b5dbe52.log",
    "309534287592: cwd=C:\\Projects\\IndiaWorks; argv=['C:\\\\Program Files\\\\dotnet\\\\dotnet.EXE', 'test', 'IndiaWorks.slnx', '-c', 'Release', '--no-build']; exit=0; ACs=['AC1', 'AC2', 'AC3', 'AC4', 'AC5', 'AC6', 'AC7']; output=verification/309534287592.log",
    "AC1: CandidateContactReveal (src/backend/IndiaWorks.Domain/E11/CandidateContactReveal.cs:54-174) and CandidateContactRevealAccessService (lines 285-491) separate contact disclosure from full-profile unlock (OrganisationCandidateUnlock) and audit who (EmployerUserAccountId), when (RevealedAt), job (JobPostingId), reason (Reason), scope (RevealScope), and IdempotencyKey; verified by CandidateContactRevealTests.RevealContactAsync_HappyPath_FreeAllowanceUnlock_SeparatesDisclosureFromUnlockAndAuditsWhoWhenJobReason and RevealContactAsync_WhenCandidateNotUnlocked_DeniesWithContactRevealNotAllowed.",
    "AC2: Verified by CandidateContactRevealTests (7/7 passed) and CandidateContactRevealModelConfigurationTests.CleanSqlServer_MigrationApplies_PersistsReveal_And_RejectsConstraintViolations (2/2 passed) that an authorised actor with active discoverable CandidateProfile, granted EmployerContact CandidateConsent, and OrganisationCandidateUnlock receives a deterministic CandidateContactRevealReadModel and persists CandidateContactReveal.",
    "AC3: Verified by dotnet ef database update (proof 21ac66bad204), dotnet ef migrations list (proof 8ea41416068a), and CandidateContactRevealModelConfigurationTests.CleanSqlServer_MigrationApplies_PersistsReveal_And_RejectsConstraintViolations (proof 050bf36a416a) applying all migrations through 20261015151214_IW8_220_CandidateContactReveal cleanly to an empty SQL Server database.",
    "AC4: Verified by CandidateContactRevealModelConfigurationTests.CleanSqlServer_MigrationApplies_PersistsReveal_And_RejectsConstraintViolations (src/backend/IndiaWorks.Infrastructure/Persistence/Configurations/E11/CandidateContactRevealConfiguration.cs:58-95) where SQL Server and EF Core reject duplicate (OrganisationId, IdempotencyKey) via UQ_Reveal_Idempotency and unknown CandidateProfileId via FK_CandidateContactReveal_CandidateProfiles_CandidateProfileId with DbUpdateException.",
    "AC5: CandidateContactReveal reuses existing Organisation, UserAccount, CandidateProfile, CandidateConsent, OrganisationCandidateUnlock, JobPosting, and EntitlementUsageEvent contracts from IW8-070 and IW8-120 without introducing parallel tables or concepts; verified by ProjectDependencyTests and CandidateContactRevealModelConfigurationTests.",
    "AC6: All story validation commands succeeded: dotnet build IndiaWorks.slnx -c Release (proof 0b302b5dbe52), dotnet test IndiaWorks.slnx -c Release --no-build (proof 309534287592: 1 Architecture, 641 Domain, 617 Application, 342 Integration passed, 0 failed), dotnet ef migrations list (proof 8ea41416068a), and dotnet ef database update (proof 21ac66bad204).",
    "AC7: CandidateContactReveal and CandidateContactRevealReadModel store only audit IDs, scope, reason, idempotency key, and timestamps with no raw phone, email, OTP, token, Aadhaar, or PAN fields or log output; verified by CandidateContactRevealTests.CandidateContactReveal_ContainsNoRawContactIdentityOrSecretFields."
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
