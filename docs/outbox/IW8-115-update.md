# IW8-115: Create lightweight CandidateProfile entity and defaults

Sprint: Sprint 6
Outcome: DONE

Created lightweight CandidateProfile entity in E06 with CandidateProfileStatus/CandidateVisibilityStatus enums, EF configuration with unique UserAccountId index, FK relationships to OrganisationCandidateUnlock and CandidatePaywallEvent, and generated migration IW8-115_CandidateProfile. All 610 tests pass (0 failed).

```json
{
  "story_id": "IW8-115",
  "outcome": "DONE",
  "summary": "Created lightweight CandidateProfile entity in E06 with CandidateProfileStatus/CandidateVisibilityStatus enums, EF configuration with unique UserAccountId index, FK relationships to OrganisationCandidateUnlock and CandidatePaywallEvent, and generated migration IW8-115_CandidateProfile. All 610 tests pass (0 failed).",
  "files_changed": [
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Domain\\E06\\CandidateProfile.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Domain\\E06\\CandidateProfileStatus.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Domain\\E06\\CandidateVisibilityStatus.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Infrastructure\\Migrations\\AppDbContextModelSnapshot.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Infrastructure\\Persistence\\AppDbContext.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Infrastructure\\Persistence\\Configurations\\E04\\CandidatePaywallEventConfiguration.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Infrastructure\\Persistence\\Configurations\\E04\\OrganisationCandidateUnlockConfiguration.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Infrastructure\\Persistence\\Configurations\\E06\\CandidateProfileConfiguration.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Infrastructure\\Persistence\\Migrations\\20261011185045_IW8-115_CandidateProfile.Designer.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Infrastructure\\Persistence\\Migrations\\20261011185045_IW8-115_CandidateProfile.cs",
    "C:\\Projects\\IndiaWorks\\tests\\IndiaWorks.Domain.Tests\\E06\\CandidateProfileTests.cs",
    "C:\\Projects\\IndiaWorks\\tests\\IndiaWorks.IntegrationTests\\Database\\E06\\CandidateProfileModelConfigurationTests.cs"
  ],
  "verification": [
    "ab71e58e1150: cwd=C:\\Projects\\IndiaWorks\\src\\backend; argv=['C:\\\\Program Files\\\\dotnet\\\\dotnet.EXE', 'build', 'IndiaWorks.slnx', '-c', 'Debug']; exit=1; ACs=['AC1', 'AC2']; output=verification/ab71e58e1150.log",
    "ab05ed20b85f: cwd=C:\\Projects\\IndiaWorks; argv=['C:\\\\Program Files\\\\dotnet\\\\dotnet.EXE', 'build', 'IndiaWorks.slnx', '-c', 'Debug']; exit=0; ACs=['AC1', 'AC2']; output=verification/ab05ed20b85f.log",
    "951d903eeb8e: cwd=C:\\Projects\\IndiaWorks; argv=['C:\\\\Program Files\\\\dotnet\\\\dotnet.EXE', 'test', 'IndiaWorks.slnx', '-c', 'Debug', '--no-build', '--filter', 'FullyQualifiedName~CandidateProfile']; exit=0; ACs=['AC1', 'AC2', 'AC6']; output=verification/951d903eeb8e.log",
    "8083ccd62aed: cwd=C:\\Projects\\IndiaWorks; argv=['C:\\\\Program Files\\\\dotnet\\\\dotnet.EXE', 'ef', 'migrations', 'add', 'IW8-115_CandidateProfile', '--project', 'src/backend/IndiaWorks.Infrastructure', '--startup-project', 'src/backend/IndiaWorks.Api']; exit=0; ACs=['AC3', 'AC4']; output=verification/8083ccd62aed.log",
    "b08ad59e9ae4: cwd=C:\\Projects\\IndiaWorks; argv=['C:\\\\Program Files\\\\dotnet\\\\dotnet.EXE', 'build', 'IndiaWorks.slnx', '-c', 'Release']; exit=0; ACs=['AC1', 'AC2', 'AC3', 'AC4', 'AC5', 'AC6', 'AC7']; output=verification/b08ad59e9ae4.log",
    "1d373d500c36: cwd=C:\\Projects\\IndiaWorks; argv=['C:\\\\Program Files\\\\dotnet\\\\dotnet.EXE', 'test', 'IndiaWorks.slnx', '-c', 'Release', '--no-build']; exit=0; ACs=['AC1', 'AC2', 'AC3', 'AC4', 'AC5', 'AC6', 'AC7']; output=verification/1d373d500c36.log",
    "df1c05af64cf: cwd=C:\\Projects\\IndiaWorks; argv=['C:\\\\Program Files\\\\dotnet\\\\dotnet.EXE', 'ef', 'migrations', 'list', '--project', 'src/backend/IndiaWorks.Infrastructure', '--startup-project', 'src/backend/IndiaWorks.Api']; exit=0; ACs=['AC3']; output=verification/df1c05af64cf.log",
    "AC1: CandidateProfile.Create(userAccountId) factory requires no resume/education; entity has no navigation properties for those concepts",
    "AC2: Domain tests verify factory sets defaults (Active status, Limited visibility, trimmed display name) and persistence-ready state",
    "AC3: Migration 20261011185045_IW8-115_CandidateProfile generated and listed successfully via dotnet ef migrations list",
    "AC4: Migration creates unique index UX_CandidateProfiles_UserAccountId and FK constraints to OrganisationCandidateUnlocks and CandidatePaywallEvents with Restrict delete",
    "AC5: Entity reuses existing UserAccount (E01) and Geography (E03) concepts; no parallel source of truth introduced",
    "AC6: dotnet build Release succeeds; dotnet test Release passes 610 tests (0 failed, 62 skipped for Docker)",
    "AC7: Entity contains no contact/identity/OTP/token fields; only UserAccountId FK and optional DisplayName"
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
