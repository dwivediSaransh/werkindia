# IW8-262: Add Hot Chocolate DataLoaders for relationship-heavy fields

Sprint: Sprint 14
Outcome: DONE

Added Hot Chocolate DataLoaders for relationship-heavy fields (Organisations, JobPostings, CandidateProfiles, Roles, Skills, Geographies) to eliminate N+1 queries.

```json
{
  "story_id": "IW8-262",
  "outcome": "DONE",
  "summary": "Added Hot Chocolate DataLoaders for relationship-heavy fields (Organisations, JobPostings, CandidateProfiles, Roles, Skills, Geographies) to eliminate N+1 queries.",
  "files_changed": [
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Api\\GraphQL\\E15\\DataLoaders\\CandidateProfileBatchDataLoader.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Api\\GraphQL\\E15\\DataLoaders\\GeographyBatchDataLoader.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Api\\GraphQL\\E15\\DataLoaders\\JobPostingBatchDataLoader.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Api\\GraphQL\\E15\\DataLoaders\\OrganisationBatchDataLoader.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Api\\GraphQL\\E15\\DataLoaders\\RoleBatchDataLoader.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Api\\GraphQL\\E15\\DataLoaders\\SkillBatchDataLoader.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Api\\GraphQL\\E15\\ExposeQueries.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Api\\GraphQL\\E15\\Types\\DataLoaderGraphQLTypes.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Api\\Program.cs",
    "C:\\Projects\\IndiaWorks\\tests\\IndiaWorks.IntegrationTests\\GraphQL\\E15\\AddGraphQLTests.cs"
  ],
  "verification": [
    "ab2d1bb2727b: cwd=C:\\Projects\\IndiaWorks; argv=['C:\\\\Program Files\\\\dotnet\\\\dotnet.EXE', 'test', 'tests/IndiaWorks.IntegrationTests/IndiaWorks.IntegrationTests.csproj', '-c', 'Release', '--filter', 'FullyQualifiedName~E15.AddGraphQLTests']; exit=0; ACs=['AC1', 'AC2', 'AC3', 'AC4', 'AC5']; output=verification/ab2d1bb2727b.log",
    "854e2edc291b: cwd=C:\\Projects\\IndiaWorks; argv=['C:\\\\Program Files\\\\dotnet\\\\dotnet.EXE', 'build', 'IndiaWorks.slnx', '-c', 'Release']; exit=0; ACs=['AC1', 'AC2', 'AC3', 'AC4', 'AC5']; output=verification/854e2edc291b.log",
    "AC1: Implemented GreenDonut BatchDataLoader classes for Organisation, JobPosting, CandidateProfile, Role, Skill, and Geography to batch loads and eliminate N+1 queries; verified in AddGraphQLTests.",
    "AC2: Exposed batch query operations in E15 and verified end-to-end execution against GraphQL endpoint returning expected payload collections.",
    "AC3: No new parallel domain tables or concepts added; directly projects existing canonical entities from AppDbContext.",
    "AC4: Automated tests passed (5 passed in AddGraphQLTests) and Release build succeeded with 0 errors.",
    "AC5: CandidateProfileDataLoaderPayload strictly excludes PII, contact numbers, email, Aadhaar, and PAN; unit test confirms no sensitive properties."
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
