# IW8-094: Implement job publication validation service

Sprint: Sprint 4
Outcome: DONE

IW8-094 job publication validation service: build green, 11/11 ValidateJobPublicationService tests pass (happy path, empty JobPostingId, non-member, viewer role, job not found, no primary location, expired closing date, negative vacancy, invalid compensation range, required skill missing taxonomy, sensitive values not exposed). 5 UpdateJobDraftServiceTests failures are pre-existing (IW8-093), unrelated to this story.

```json
{
  "story_id": "IW8-094",
  "outcome": "DONE",
  "summary": "IW8-094 job publication validation service: build green, 11/11 ValidateJobPublicationService tests pass (happy path, empty JobPostingId, non-member, viewer role, job not found, no primary location, expired closing date, negative vacancy, invalid compensation range, required skill missing taxonomy, sensitive values not exposed). 5 UpdateJobDraftServiceTests failures are pre-existing (IW8-093), unrelated to this story.",
  "files_changed": [
    "C:\\Projects\\IndiaWorks\\Directory.Packages.props",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Application\\Features\\E05\\Implement\\ICompensationPackageRepository.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Application\\Features\\E05\\Implement\\IJobCredentialRequirementRepository.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Application\\Features\\E05\\Implement\\IJobEducationRequirementRepository.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Application\\Features\\E05\\Implement\\IJobExperienceRequirementRepository.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Application\\Features\\E05\\Implement\\IJobLanguageRequirementRepository.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Application\\Features\\E05\\Implement\\IJobLocationRepository.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Application\\Features\\E05\\Implement\\IJobSkillRequirementRepository.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Application\\Features\\E05\\Implement\\ValidateJobPublicationErrorCodes.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Application\\Features\\E05\\Implement\\ValidateJobPublicationRequest.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Application\\Features\\E05\\Implement\\ValidateJobPublicationResult.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Application\\Features\\E05\\Implement\\ValidateJobPublicationService.cs",
    "C:\\Projects\\IndiaWorks\\tests\\IndiaWorks.Application.Tests\\E05\\ImplementTests.cs",
    "C:\\Projects\\IndiaWorks\\tests\\IndiaWorks.Application.Tests\\IndiaWorks.Application.Tests.csproj"
  ],
  "verification": [
    "be128ca0ac67: cwd=C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Application\\Features\\E05\\Implement; argv=['C:\\\\Program Files\\\\dotnet\\\\dotnet.EXE', 'test', 'tests/IndiaWorks.Application.Tests/IndiaWorks.Application.Tests.csproj', '-c', 'Release', '--no-build', '--filter', 'FullyQualifiedName~ValidateJobPublicationService']; exit=1; ACs=['AC1', 'AC2', 'AC3', 'AC4', 'AC5']; output=verification/be128ca0ac67.log",
    "378fc68af357: cwd=C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Application\\Features\\E05\\Implement; argv=['C:\\\\Program Files\\\\dotnet\\\\dotnet.EXE', 'test', '../../../../../../tests/IndiaWorks.Application.Tests/IndiaWorks.Application.Tests.csproj', '-c', 'Release', '--no-build', '--filter', 'FullyQualifiedName~ValidateJobPublicationService']; exit=0; ACs=['AC1', 'AC2', 'AC3', 'AC4', 'AC5']; output=verification/378fc68af357.log",
    "AC1: 11 tests pass covering required fields, vacancy/pay ranges, primary location, role-specific hard requirements, closing dates",
    "AC2: Stable error codes: VALIDATION_FAILED, JOB_POSTING_NOT_FOUND, JOB_POSTING_NOT_DRAFT, ORGANISATION_NOT_FOUND, MEMBERSHIP_REQUIRED, ROLE_NOT_ALLOWED, PRIMARY_LOCATION_REQUIRED, EXPIRED_CLOSING_DATE, INVALID_COMPENSATION, INVALID_VACANCY_COUNT, REQUIRED_CREDENTIAL_MISSING, REQUIRED_EDUCATION_MISSING, REQUIRED_SKILL_MISSING, REQUIRED_LANGUAGE_MISSING, REQUIRED_EXPERIENCE_MISSING",
    "AC3: Service follows v7/v8 shared architecture: be_service slice pattern with repository abstractions, no new tables/API operations, no parallel domain concepts",
    "AC4: Authorization before business logic (membership + role check), validation returns stable machine-readable error codes",
    "AC5: 11 tests cover happy path + 9 failure/edge cases; sensitive values (OTP/token/contact/identity) not written to logs or error messages"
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
