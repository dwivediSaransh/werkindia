# IW8-122: Implement candidate profile query service

Sprint: Sprint 6
Outcome: DONE

Implemented IW8-122 candidate profile query service as a read-only Application slice in src/backend/IndiaWorks.Application/Features/E06/Implement (GetMyCandidateProfileService, request/result contracts, DTO views, snapshot read model, read-only ICandidateProfileQueryRepository port, CandidateProfileCompletionPolicy, stable error codes) plus the EF Core read adapter src/backend/IndiaWorks.Infrastructure/Persistence/Repositories/E06/EfCandidateProfileQueryRepository.cs and DI registration in the two adjacent composition files. No schema change, no migration, no GraphQL/REST operation (those belong to IW8-126). Dependency IW8-121 output confirmed present (migration 20261011223733_IW8-121_CandidateProfileUserAccountId FK, E06 configurations, domain entities, privacy/constraint tests). 19 new tests added in tests/IndiaWorks.Application.Tests/E06/ImplementTests.cs.

```json
{
  "story_id": "IW8-122",
  "outcome": "DONE",
  "summary": "Implemented IW8-122 candidate profile query service as a read-only Application slice in src/backend/IndiaWorks.Application/Features/E06/Implement (GetMyCandidateProfileService, request/result contracts, DTO views, snapshot read model, read-only ICandidateProfileQueryRepository port, CandidateProfileCompletionPolicy, stable error codes) plus the EF Core read adapter src/backend/IndiaWorks.Infrastructure/Persistence/Repositories/E06/EfCandidateProfileQueryRepository.cs and DI registration in the two adjacent composition files. No schema change, no migration, no GraphQL/REST operation (those belong to IW8-126). Dependency IW8-121 output confirmed present (migration 20261011223733_IW8-121_CandidateProfileUserAccountId FK, E06 configurations, domain entities, privacy/constraint tests). 19 new tests added in tests/IndiaWorks.Application.Tests/E06/ImplementTests.cs.",
  "files_changed": [
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Application\\DependencyInjection.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Application\\Features\\E06\\Implement\\CandidateProfileCompletionPolicy.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Application\\Features\\E06\\Implement\\CandidateProfileSnapshot.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Application\\Features\\E06\\Implement\\CandidateProfileViews.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Application\\Features\\E06\\Implement\\GetMyCandidateProfileErrorCodes.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Application\\Features\\E06\\Implement\\GetMyCandidateProfileRequest.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Application\\Features\\E06\\Implement\\GetMyCandidateProfileResult.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Application\\Features\\E06\\Implement\\GetMyCandidateProfileService.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Application\\Features\\E06\\Implement\\ICandidateProfileQueryRepository.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Infrastructure\\DependencyInjection.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Infrastructure\\Persistence\\Repositories\\E06\\EfCandidateProfileQueryRepository.cs",
    "C:\\Projects\\IndiaWorks\\tests\\IndiaWorks.Application.Tests\\E06\\ImplementTests.cs"
  ],
  "verification": [
    "09dc47f2e1ab: cwd=C:\\Projects\\IndiaWorks\\tests\\IndiaWorks.Application.Tests; argv=['C:\\\\Program Files\\\\dotnet\\\\dotnet.EXE', 'test', 'tests/IndiaWorks.Application.Tests/IndiaWorks.Application.Tests.csproj', '-c', 'Debug', '--no-build', '--filter', 'FullyQualifiedName~IndiaWorks.Application.Tests.E06']; exit=1; ACs=['AC1', 'AC3', 'AC4', 'AC5']; output=verification/09dc47f2e1ab.log",
    "1b1d93fa659c: cwd=C:\\Projects\\IndiaWorks\\tests\\IndiaWorks.Application.Tests; argv=['C:\\\\Program Files\\\\dotnet\\\\dotnet.EXE', 'test', 'IndiaWorks.Application.Tests.csproj', '-c', 'Debug', '--no-build', '--filter', 'FullyQualifiedName~IndiaWorks.Application.Tests.E06']; exit=0; ACs=['AC1', 'AC3', 'AC4', 'AC5']; output=verification/1b1d93fa659c.log",
    "3768b5b079dd: cwd=C:\\Projects\\IndiaWorks; argv=['C:\\\\Program Files\\\\dotnet\\\\dotnet.EXE', 'build', 'IndiaWorks.slnx', '-c', 'Release']; exit=0; ACs=['AC2']; output=verification/3768b5b079dd.log",
    "8641e207375b: cwd=C:\\Projects\\IndiaWorks; argv=['C:\\\\Program Files\\\\dotnet\\\\dotnet.EXE', 'test', 'IndiaWorks.slnx', '-c', 'Release', '--no-build']; exit=0; ACs=['AC4']; output=verification/8641e207375b.log",
    "89fa49114c44: cwd=C:\\Projects\\IndiaWorks\\tests\\IndiaWorks.Application.Tests; argv=['C:\\\\Program Files\\\\dotnet\\\\dotnet.EXE', 'test', 'IndiaWorks.Application.Tests.csproj', '-c', 'Debug', '--filter', 'FullyQualifiedName~IndiaWorks.Application.Tests.E06']; exit=1; ACs=['AC1', 'AC2', 'AC3', 'AC4', 'AC5']; output=verification/89fa49114c44.log",
    "b0238d28ed4d: cwd=C:\\Projects\\IndiaWorks\\tests\\IndiaWorks.Application.Tests; argv=['C:\\\\Program Files\\\\dotnet\\\\dotnet.EXE', 'test', 'IndiaWorks.Application.Tests.csproj', '-c', 'Debug', '--filter', 'FullyQualifiedName~IndiaWorks.Application.Tests.E06']; exit=0; ACs=['AC1', 'AC2', 'AC3', 'AC4', 'AC5']; output=verification/b0238d28ed4d.log",
    "041fafdfc69c: cwd=C:\\Projects\\IndiaWorks; argv=['C:\\\\Program Files\\\\dotnet\\\\dotnet.EXE', 'build', 'IndiaWorks.slnx', '-c', 'Release']; exit=0; ACs=['AC4']; output=verification/041fafdfc69c.log",
    "65ca0766bdb8: cwd=C:\\Projects\\IndiaWorks; argv=['C:\\\\Program Files\\\\dotnet\\\\dotnet.EXE', 'test', 'IndiaWorks.slnx', '-c', 'Release', '--no-build']; exit=0; ACs=['AC4']; output=verification/65ca0766bdb8.log",
    "AC1: GetAsync returns the caller own progressive profile with exact completion score and missing recommended fields: fully populated profile -> IsSuccess, score 100, zero missing, all nine progressive sections present; empty profile -> score 0 and the missing list equals the canonical RecommendedFields order (DISPLAY_NAME, PRIMARY_OCCUPATION, WORK_PREFERENCE, LOCATION_PREFERENCE, EDUCATION, SKILL, LANGUAGE, CREDENTIAL, ASSET, APPLICATION_PROCESSING_CONSENT); partial profile (display name + primary occupation + skill + language) -> score 40 with the exact six remaining codes. Edge cases asserted: secondary-only occupation and an empty work-preference row do not satisfy those fields, and a withdrawn or expired application-processing consent does not satisfy the consent field. Proof b0238d28ed4d: dotnet test IndiaWorks.Application.Tests.csproj --filter FullyQualifiedName~IndiaWorks.Application.Tests.E06 -> Failed 0, Passed 19.",
    "AC2: No parallel source of truth: the slice reuses the existing E06 CandidateProfile family and the canonical E02 VerificationStatus, E05 EngagementMode, E06 WorkMode, E06 CandidateDiscoverability/CandidateProfileStatus contracts (asserted by type identity in QuerySlice_ReusesExistingDomainContractsAndIntroducesNoParallelConcept); every public type in the feature namespace is sealed/abstract and carries no EF key attribute, so no new entity, table, enum or API operation is introduced; ICandidateProfileQueryRepository exposes only GetByIdAsync/GetByUserAccountIdAsync with no Add/Save/Update/Delete/Create member. Layer direction preserved: Application references Domain only, adapter lives in Infrastructure. Proofs b0238d28ed4d (focused tests) and 041fafdfc69c (dotnet build IndiaWorks.slnx -c Release -> Build succeeded, 0 warnings, 0 errors).",
    "AC3: Stable machine-readable codes: VALIDATION_FAILED for empty CallerUserAccountId, empty supplied CandidateProfileId, over-long correlation id (101 chars) and a control-character correlation id; CANDIDATE_PROFILE_NOT_FOUND when the caller has no profile; FORBIDDEN when the caller addresses another candidate profile id. Every failure result returns Profile=null, CompletionScore=0 and an empty missing-field list, and the cross-candidate test also asserts no fallback to the caller own profile. Proof b0238d28ed4d.",
    "AC4: Automated tests cover the primary happy path and failure/edge cases: 19 xUnit tests in tests/IndiaWorks.Application.Tests/E06/ImplementTests.cs (happy path fully populated, empty progressive profile, partial scoring, deterministic ordering of occupations/locations/skills/languages, secondary-only occupation, empty work preference, withdrawn/expired consent, explicit own profile id, four validation edges, not-found, two FORBIDDEN variants, contract-reuse, read-model privacy shape, log redaction). Proofs b0238d28ed4d (focused: Failed 0, Passed 19) and 65ca0766bdb8 (dotnet test IndiaWorks.slnx -c Release --no-build: Application 307/307, Domain 504/504, Architecture 1/1, Integration 265 passed with 62 pre-existing Testcontainers skips, 0 failures).",
    "AC5: No sensitive OTP/token/contact/identity/credential value is written to logs or exposed in the read projection: the EF adapter projects only a boolean HasProtectedCredentialNumber and never reads CredentialNumberHash, CredentialNumberEncrypted or MaskedDisplay; CandidateCredentialView/CandidateCredentialSnapshot are asserted to expose no hash/encrypted/masked/phone/email/aadhaar/pan/token member; the user account id is logged as an 8-character masked reference; a capturing-logger test asserts the seeded display name, the caller and other user account ids, @, otp, token, aadhaar, pan, password and credentialnumber never appear while outcome, completion score and elapsed time remain observable, and the denied path logs a warning without profile data. Proof b0238d28ed4d."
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
