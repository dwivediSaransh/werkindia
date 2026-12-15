# IW8-275: Create deterministic UAT/demo seed pack

Sprint: Sprint 14
Outcome: DONE

Created and verified deterministic UAT/demo seed pack containing synthetic organisations, subscription tiers, taxonomy, candidates, jobs, and boundary edge cases with strict production PII exclusion.

```json
{
  "story_id": "IW8-275",
  "outcome": "DONE",
  "summary": "Created and verified deterministic UAT/demo seed pack containing synthetic organisations, subscription tiers, taxonomy, candidates, jobs, and boundary edge cases with strict production PII exclusion.",
  "files_changed": [
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Infrastructure\\Persistence\\Seed\\DeterministicUatDemoSeedPack.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Infrastructure\\Persistence\\Seed\\create-deterministic-uat-demo-seed-pack.json",
    "C:\\Projects\\IndiaWorks\\tests\\IndiaWorks.IntegrationTests\\Seed\\DeterministicUatDemoSeedPackTests.cs"
  ],
  "verification": [
    "61d1fbc6b7ac: cwd=C:\\Projects\\IndiaWorks; argv=['C:\\\\Program Files\\\\dotnet\\\\dotnet.EXE', 'test', 'tests/IndiaWorks.IntegrationTests/IndiaWorks.IntegrationTests.csproj', '-c', 'Release', '--filter', 'FullyQualifiedName~DeterministicUatDemoSeedPackTests']; exit=1; ACs=['AC1', 'AC2', 'AC3', 'AC4', 'AC5']; output=verification/61d1fbc6b7ac.log",
    "dd5a82c78d80: cwd=C:\\Projects\\IndiaWorks; argv=['C:\\\\Program Files\\\\dotnet\\\\dotnet.EXE', 'test', 'tests/IndiaWorks.IntegrationTests/IndiaWorks.IntegrationTests.csproj', '-c', 'Release', '--filter', 'FullyQualifiedName~DeterministicUatDemoSeedPackTests']; exit=0; ACs=['AC1', 'AC2', 'AC3', 'AC4', 'AC5']; output=verification/dd5a82c78d80.log",
    "2d982ece34fc: cwd=C:\\Projects\\IndiaWorks; argv=['C:\\\\Program Files\\\\dotnet\\\\dotnet.EXE', 'build', 'IndiaWorks.slnx', '-c', 'Release']; exit=0; ACs=['AC1', 'AC2', 'AC3', 'AC4', 'AC5']; output=verification/2d982ece34fc.log",
    "AC1: Created comprehensive deterministic UAT seed pack with organisations, plans, taxonomy, candidates, jobs, and edge cases (5-unlock boundary, consent withdrawal, employer block), all verified via 5 passing tests.",
    "AC2: Follows v7/v8 clean architecture and existing seed patterns without creating parallel sources of truth or modifying immutable baseline schemas.",
    "AC3: Enforces machine-readable validation error handling (ArgumentException, InvalidOperationException) on missing or malformed seed configurations.",
    "AC4: Automated tests cover happy path deserialization, full domain coverage, edge cases, and 2 distinct PII rejection failure paths (real email domains and non-fictitious phone formats).",
    "AC5: Strict production PII exclusion rules guarantee that all candidate records use synthetic .test/.internal domains and fictitious +91-55555-* phone series with zero Aadhaar/PAN values."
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
