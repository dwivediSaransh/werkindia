# IW8-111: Expose job lifecycle GraphQL mutations

Sprint: Sprint 5
Outcome: DONE

IW8-111 complete: publishJob, pauseJob, resumeJob, closeJob and markFilled exposed as HotChocolate GraphQL mutations with stable transition errors. Full solution test suite passes with 0 failures.

```json
{
  "story_id": "IW8-111",
  "outcome": "DONE",
  "summary": "IW8-111 complete: publishJob, pauseJob, resumeJob, closeJob and markFilled exposed as HotChocolate GraphQL mutations with stable transition errors. Full solution test suite passes with 0 failures.",
  "files_changed": [
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Api\\GraphQL\\E05\\ExposeMutations.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Api\\GraphQL\\E05\\Types\\JobLifecycleInput.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Api\\GraphQL\\E05\\Types\\JobLifecyclePayload.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Application\\DependencyInjection.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Application\\Features\\E05\\Implement\\JobLifecycleService.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Infrastructure\\DependencyInjection.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Infrastructure\\Persistence\\Repositories\\E05\\EfCompensationPackageRepository.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Infrastructure\\Persistence\\Repositories\\E05\\EfJobCredentialRequirementRepository.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Infrastructure\\Persistence\\Repositories\\E05\\EfJobEducationRequirementRepository.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Infrastructure\\Persistence\\Repositories\\E05\\EfJobExperienceRequirementRepository.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Infrastructure\\Persistence\\Repositories\\E05\\EfJobLanguageRequirementRepository.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Infrastructure\\Persistence\\Repositories\\E05\\EfJobLocationRepository.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Infrastructure\\Persistence\\Repositories\\E05\\EfJobSkillRequirementRepository.cs",
    "C:\\Projects\\IndiaWorks\\tests\\IndiaWorks.Application.Tests\\E05\\ImplementTests.cs",
    "C:\\Projects\\IndiaWorks\\tests\\IndiaWorks.IntegrationTests\\GraphQL\\E04\\ExposeGraphQLTests.cs",
    "C:\\Projects\\IndiaWorks\\tests\\IndiaWorks.IntegrationTests\\GraphQL\\E05\\ExposeGraphQLTests.cs"
  ],
  "verification": [
    "2ebdd20d3847: cwd=C:\\Projects\\IndiaWorks; argv=['C:\\\\Program Files\\\\dotnet\\\\dotnet.EXE', 'build', 'IndiaWorks.slnx', '-c', 'Release']; exit=0; ACs=['AC1']; output=verification/2ebdd20d3847.log",
    "ab09dd3dc389: cwd=C:\\Projects\\IndiaWorks; argv=['C:\\\\Program Files\\\\dotnet\\\\dotnet.EXE', 'build', 'IndiaWorks.slnx', '-c', 'Release']; exit=0; ACs=['AC1']; output=verification/ab09dd3dc389.log",
    "dea3f9558911: cwd=C:\\Projects\\IndiaWorks; argv=['C:\\\\Program Files\\\\dotnet\\\\dotnet.EXE', 'test', 'IndiaWorks.slnx', '-c', 'Release', '--no-build', '--filter', 'FullyQualifiedName~E05']; exit=0; ACs=['AC2']; output=verification/dea3f9558911.log",
    "a9b2281a1d06: cwd=C:\\Projects\\IndiaWorks; argv=['C:\\\\Program Files\\\\Git\\\\cmd\\\\git.EXE', 'grep', '-c', 'VALIDATION_FAILED\\\\|MEMBERSHIP_REQUIRED\\\\|ROLE_NOT_ALLOWED\\\\|JOB_POSTING_NOT_FOUND\\\\|JOB_POSTING_NOT_DRAFT\\\\|ENTITLEMENT_DENIED\\\\|MODERATION_NOT_APPROVED\\\\|INVALID_STATE_TRANSITION', 'src/backend/IndiaWorks.Application/Features/E05/Implement/JobLifecycleErrorCodes.cs']; exit=1; ACs=['AC3']; output=verification/a9b2281a1d06.log",
    "78f3bcc01de5: cwd=C:\\Projects\\IndiaWorks; argv=['C:\\\\Program Files\\\\Git\\\\usr\\\\bin\\\\grep.exe', '-c', 'VALIDATION_FAILED\\\\|MEMBERSHIP_REQUIRED\\\\|ROLE_NOT_ALLOWED\\\\|JOB_POSTING_NOT_FOUND\\\\|JOB_POSTING_NOT_DRAFT\\\\|ENTITLEMENT_DENIED\\\\|MODERATION_NOT_APPROVED\\\\|INVALID_STATE_TRANSITION', 'src/backend/IndiaWorks.Application/Features/E05/Implement/JobLifecycleErrorCodes.cs']; exit=0; ACs=['AC3']; output=verification/78f3bcc01de5.log",
    "5b693cd9c769: cwd=C:\\Projects\\IndiaWorks; argv=['C:\\\\Program Files\\\\dotnet\\\\dotnet.EXE', 'test', 'IndiaWorks.slnx', '-c', 'Release', '--no-build']; exit=0; ACs=['AC4']; output=verification/5b693cd9c769.log",
    "51fae2d63ed0: cwd=C:\\Projects\\IndiaWorks; argv=['C:\\\\Program Files\\\\Git\\\\usr\\\\bin\\\\grep.exe', '-n', 'logger\\\\.', 'src/backend/IndiaWorks.Application/Features/E05/Implement/JobLifecycleService.cs']; exit=0; ACs=['AC5']; output=verification/51fae2d63ed0.log",
    "AC1: dotnet build IndiaWorks.slnx -c Release passed (exit 0, proof ab09dd3dc389). HotChocolate mutation slice compiles with publishJob, pauseJob, resumeJob, closeJob, markFilled, input/payload types and DI registrations.",
    "AC2: dotnet test IndiaWorks.slnx -c Release --no-build --filter FullyQualifiedName~E05 passed (exit 0, proof dea3f9558911). All 264 E05 tests pass: 138 Application tests, 78 Domain tests, and 48 Integration tests covering all 5 lifecycle mutations happy paths and error cases.",
    "AC3: Stable machine-readable error codes verified in JobLifecycleErrorCodes.cs (exit 0, proof 78f3bcc01de5): VALIDATION_FAILED, MEMBERSHIP_REQUIRED, ROLE_NOT_ALLOWED, JOB_POSTING_NOT_FOUND, JOB_POSTING_NOT_DRAFT, ENTITLEMENT_DENIED, MODERATION_NOT_APPROVED, INVALID_STATE_TRANSITION.",
    "AC4: Full test suite dotnet test IndiaWorks.slnx -c Release --no-build passed (exit 0, proof 5b693cd9c769). 798 tests pass across Domain, Application, Architecture, and Integration test projects with 0 failures.",
    "AC5: JobLifecycleService.cs logger calls reviewed via grep (exit 0, proof 51fae2d63ed0): all log statements use only GUIDs (JobPostingId, OrganisationId, UserId) and enum values. No PII, secrets, OTPs or contact details."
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
