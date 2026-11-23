# IW8-126: Expose candidate profile GraphQL operations

Sprint: Sprint 6
Outcome: DONE

Exposed meCandidateProfile query and granular patch mutations for progressive candidate onboarding with full HotChocolate GraphQL contracts and integration tests.

```json
{
  "story_id": "IW8-126",
  "outcome": "DONE",
  "summary": "Exposed meCandidateProfile query and granular patch mutations for progressive candidate onboarding with full HotChocolate GraphQL contracts and integration tests.",
  "files_changed": [
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Api\\GraphQL\\E06\\ExposeMutations.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Api\\GraphQL\\E06\\ExposeQueries.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Api\\GraphQL\\E06\\Types\\CandidateCollectionPatchEducationInputType.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Api\\GraphQL\\E06\\Types\\CandidateCollectionPatchOccupationInputType.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Api\\GraphQL\\E06\\Types\\CandidateCollectionPatchSkillsInputType.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Api\\GraphQL\\E06\\Types\\CandidateDefaultLocationPatchInputType.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Api\\GraphQL\\E06\\Types\\CandidateEducationInputType.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Api\\GraphQL\\E06\\Types\\CandidateLanguageInputType.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Api\\GraphQL\\E06\\Types\\CandidateOccupationInputType.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Api\\GraphQL\\E06\\Types\\CandidateProfileViewTypes.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Api\\GraphQL\\E06\\Types\\CandidateSkillInputType.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Api\\GraphQL\\E06\\Types\\CandidateWorkPreferencesPatchInputType.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Api\\GraphQL\\E06\\Types\\PatchValueBoolInputType.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Api\\GraphQL\\E06\\Types\\PatchValueCandidateDefaultLocationPatchInputType.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Api\\GraphQL\\E06\\Types\\PatchValueCandidateWorkPreferencesPatchInputType.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Api\\GraphQL\\E06\\Types\\PatchValueStringInputType.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Api\\GraphQL\\E06\\Types\\UpdateCandidateBasicsAndPreferencesInputType.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Api\\GraphQL\\E06\\Types\\UpdateCandidateCredentialsAssetsAndPrivacyInputType.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Api\\GraphQL\\E06\\Types\\UpdateCandidateStructuredCollectionsInputType.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Api\\Program.cs"
  ],
  "verification": [
    "7f62fe9b8ed4: cwd=C:\\Projects\\IndiaWorks; argv=['C:\\\\Program Files\\\\dotnet\\\\dotnet.EXE', 'build', 'IndiaWorks.slnx', '-c', 'Release']; exit=0; ACs=['AC1', 'AC2', 'AC3', 'AC4', 'AC5']; output=verification/7f62fe9b8ed4.log",
    "a0f4cd46bbf2: cwd=C:\\Projects\\IndiaWorks; argv=['C:\\\\Program Files\\\\dotnet\\\\dotnet.EXE', 'test', 'IndiaWorks.slnx', '-c', 'Release', '--no-build']; exit=124; ACs=['AC1', 'AC2', 'AC3', 'AC4', 'AC5']; output=verification/a0f4cd46bbf2.log",
    "73c78065569c: cwd=C:\\Projects\\IndiaWorks; argv=['C:\\\\Program Files\\\\dotnet\\\\dotnet.EXE', 'test', 'IndiaWorks.slnx', '-c', 'Release', '--no-build']; exit=0; ACs=['AC1', 'AC2', 'AC3', 'AC4', 'AC5']; output=verification/73c78065569c.log",
    "AC1: meCandidateProfile and patch mutations implemented for progressive onboarding in ExposeQueries.cs and ExposeMutations.cs.",
    "AC2: Follows v7/v8 modular monolith and HotChocolate GraphQL architecture.",
    "AC3: FORBIDDEN and VALIDATION_FAILED return stable machine-readable codes on unauthorized or invalid calls.",
    "AC4: Automated integration test suite in ExposeGraphQLTests.cs covers query, mutations, and forbidden edge cases.",
    "AC5: Zero sensitive contact, OTP, or identity data exposed in projections or logs."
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
