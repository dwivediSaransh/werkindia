# IW8-124: Implement candidate occupations/skills/education update services

Sprint: Sprint 6
Outcome: DONE

IW8-124: added the candidate occupations/education/skills/languages update service slice (replace+merge collection patch with taxonomy validation, duplicate-key rejection, one-primary occupation and one-highest education invariants, stable error codes, narrow write port and EF adapter). 5 new Application files + 1 new EF repository, 2 DI registrations, 1 new test class (42 tests). No schema change: the IW8-121 entities/indexes were reused unchanged, so no migration was generated. Verified: dotnet build IndiaWorks.slnx -c Release (0 warnings/0 errors), E06 filter 89/89, Application.Tests 377/377, full solution test run 504 Domain + 377 Application + 265 Integration (62 pre-existing SQL Server/Testcontainers skips) + 1 Architecture, all green.

```json
{
  "story_id": "IW8-124",
  "outcome": "DONE",
  "summary": "IW8-124: added the candidate occupations/education/skills/languages update service slice (replace+merge collection patch with taxonomy validation, duplicate-key rejection, one-primary occupation and one-highest education invariants, stable error codes, narrow write port and EF adapter). 5 new Application files + 1 new EF repository, 2 DI registrations, 1 new test class (42 tests). No schema change: the IW8-121 entities/indexes were reused unchanged, so no migration was generated. Verified: dotnet build IndiaWorks.slnx -c Release (0 warnings/0 errors), E06 filter 89/89, Application.Tests 377/377, full solution test run 504 Domain + 377 Application + 265 Integration (62 pre-existing SQL Server/Testcontainers skips) + 1 Architecture, all green.",
  "files_changed": [
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Application\\DependencyInjection.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Application\\Features\\E06\\Implement\\ICandidateStructuredCollectionsWriteRepository.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Application\\Features\\E06\\Implement\\UpdateCandidateStructuredCollectionsErrorCodes.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Application\\Features\\E06\\Implement\\UpdateCandidateStructuredCollectionsRequest.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Application\\Features\\E06\\Implement\\UpdateCandidateStructuredCollectionsResult.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Application\\Features\\E06\\Implement\\UpdateCandidateStructuredCollectionsService.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Infrastructure\\DependencyInjection.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Infrastructure\\Persistence\\Repositories\\E06\\EfCandidateStructuredCollectionsWriteRepository.cs",
    "C:\\Projects\\IndiaWorks\\tests\\IndiaWorks.Application.Tests\\E06\\UpdateCandidateStructuredCollectionsTests.cs"
  ],
  "verification": [
    "f9a28b4f3d48: cwd=C:\\Projects\\IndiaWorks\\tests\\IndiaWorks.Application.Tests; argv=['C:\\\\Program Files\\\\dotnet\\\\dotnet.EXE', 'test', 'IndiaWorks.Application.Tests.csproj', '-c', 'Release', '--no-build', '--filter', 'FullyQualifiedName~IndiaWorks.Application.Tests.E06']; exit=0; ACs=['AC1', 'AC3']; output=verification/f9a28b4f3d48.log",
    "35ed17b40327: cwd=C:\\Projects\\IndiaWorks\\tests\\IndiaWorks.Application.Tests; argv=['C:\\\\Program Files\\\\dotnet\\\\dotnet.EXE', 'test', 'IndiaWorks.Application.Tests.csproj', '-c', 'Release', '--no-build']; exit=0; ACs=['AC2', 'AC5']; output=verification/35ed17b40327.log",
    "d7f4f316b460: cwd=C:\\Projects\\IndiaWorks; argv=['C:\\\\Program Files\\\\dotnet\\\\dotnet.EXE', 'build', 'IndiaWorks.slnx', '-c', 'Release']; exit=0; ACs=['AC4']; output=verification/d7f4f316b460.log",
    "7621658af6ad: cwd=C:\\Projects\\IndiaWorks; argv=['C:\\\\Program Files\\\\dotnet\\\\dotnet.EXE', 'test', 'IndiaWorks.slnx', '-c', 'Release', '--no-build']; exit=0; ACs=['AC4']; output=verification/7621658af6ad.log",
    "AC1: Replace/merge structured collections with validation and the one-primary occupation invariant. 20 new tests exercise it: replace creates the exact set and commits once (UpdateAsync_ReplaceAllCollections_CreatesTheExactSetAndCommitsOnce); merge upserts/updates/removes without touching unaddressed records (UpdateAsync_MergeUpsertAndRemove_...); replace drops omitted records and an empty list/Set(null) clears the collection; duplicate merge keys and a replace+upsert combination return VALIDATION_FAILED; a single declared primary demotes the previous primary in the same unit of work (UpdateAsync_SingleDeclaredPrimary_DemotesThePreviousPrimaryOccupation asserts exactly one IsPrimary in the persisted set) while two declared primaries return PRIMARY_OCCUPATION_CONFLICT with SaveChangesCount==0; the education analogue (HIGHEST_EDUCATION_CONFLICT + demotion) is covered too. Proven by proof f9a28b4f3d48: dotnet test ... --filter FullyQualifiedName~IndiaWorks.Application.Tests.E06 -> 89/89 passed.",
    "AC2: No parallel domain concept/table/API operation. UpdateSlice_ReusesCanonicalDomainEntitiesAndPublishedReadViews asserts by reflection that the write aggregate holds the IW8-116/117 CandidateOccupation/CandidateEducation/CandidateSkill/CandidateLanguage entities and CandidateProfile, and that the response reuses the IW8-122 CandidateOccupationView/CandidateEducationView/CandidateSkillView/CandidateLanguageView records. UpdateSlice_WritePortCannotReachConceptsOwnedByOtherStories pins the port to exactly 14 methods (no Credential/Asset/Consent/Discoverability/WorkPreference/LocationPreference/Unlock/Payment/Subscription/Entitlement name) and asserts the request contract exposes no such field. The slice also asserts no EF Key attribute and no verification-status settable input. No EF model/configuration/migration was changed (git shows only the two DI files modified). Proven by proof 35ed17b40327: full Application.Tests project -> 377/377 passed, including the pre-existing IW8-122/123 slice-type tests.",
    "AC3: Stable machine-readable codes. New UpdateCandidateStructuredCollectionsErrorCodes reuses VALIDATION_FAILED/FORBIDDEN/CANDIDATE_PROFILE_NOT_FOUND and adds ROLE_NOT_FOUND, SPECIALISATION_NOT_FOUND, SKILL_NOT_FOUND, PRIMARY_OCCUPATION_CONFLICT, HIGHEST_EDUCATION_CONFLICT. Tests assert the exact code for: empty caller/profile id, no patch, overlong and control-character correlation id, unknown role, specialisation not belonging to the role, unknown skill, non-positive taxonomy ids, negative experience months, blank education level, out-of-range completion year, overlong language code, another candidate's profile (FORBIDDEN with SaveChangesCount==0) and a missing profile. Proven by proof f9a28b4f3d48 (E06 filter, 89/89) and proof 7621658af6ad.",
    "AC4: Build and tests succeed. Proof d7f4f316b460: dotnet build IndiaWorks.slnx -c Release -> Build succeeded, 0 Warning(s), 0 Error(s). Proof 35ed17b40327: dotnet test IndiaWorks.Application.Tests.csproj -c Release --no-build -> 377/377 passed. Proof 7621658af6ad: dotnet test IndiaWorks.slnx -c Release --no-build -> Domain 504/504, Application 377/377, Integration 265 passed / 62 skipped (pre-existing SQL Server Testcontainers skips, unchanged), Architecture 1/1; 0 failures.",
    "AC5: No forbidden secret/contact/identity data in logs or projections. UpdateAsync_Success_LogsNoCandidateSuppliedTextIdentityOrCredentialValues asserts the candidate-supplied institution name, both raw caller guids and the fragments otp/token/aadhaar/pan/password/credentialnumber never appear in the captured log, while the outcome, the patched collection names, elapsed time and correlation id do; UpdateAsync_DeniedAndRejectedRequests_LogStableOutcomeAndNoProfileData asserts the same for a denied and a rejected request. The write port loads no credential/asset/consent rows and the response is the IW8-122 view set, which carries no raw contact/identity/credential material (also asserted in the IW8-122 suite). Proven by proof 35ed17b40327 (full Application.Tests project, 377/377)."
  ],
  "known_gaps": [
    "Editing an existing record does not reset its E02 verification status; re-verification on edit is not part of IW8-124 scope and is left to the verification workflow.",
    "No SQL Server/Testcontainers test was added for this slice: IW8-124 owns no schema change, and the occupation/education/skill/language constraints it relies on are already proven against real SQL Server by the IW8-121 integration tests."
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
