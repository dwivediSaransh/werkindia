# IW8-230: Apply bounded promotion boost after eligibility/relevance

Sprint: Sprint 12
Outcome: DONE

Applied bounded promotion boost after eligibility and relevance scoring; verified promotion cannot bypass hard eligibility gates and boost is capped per product

```json
{
  "story_id": "IW8-230",
  "outcome": "DONE",
  "summary": "Applied bounded promotion boost after eligibility and relevance scoring; verified promotion cannot bypass hard eligibility gates and boost is capped per product",
  "files_changed": [
    "C:\\Projects\\IndiaWorks\\Directory.Packages.props",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Application\\Features\\E12\\Apply\\ApplyJobWithPromotionBoostDto.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Application\\Features\\E12\\Apply\\ApplyJobWithPromotionBoostService.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Application\\Features\\E12\\Apply\\IApplyJobWithPromotionBoostService.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Application\\Features\\E12\\Implement\\PromotionPurchaseActivationContracts.cs",
    "C:\\Projects\\IndiaWorks\\temp_original.cs",
    "C:\\Projects\\IndiaWorks\\test_debug.cs",
    "C:\\Projects\\IndiaWorks\\test_error.txt",
    "C:\\Projects\\IndiaWorks\\test_jobposting.cs",
    "C:\\Projects\\IndiaWorks\\test_msg.cs",
    "C:\\Projects\\IndiaWorks\\test_output.txt",
    "C:\\Projects\\IndiaWorks\\test_plans.cs",
    "C:\\Projects\\IndiaWorks\\tests\\IndiaWorks.Application.Tests\\E04\\ImplementTests.cs.backup2",
    "C:\\Projects\\IndiaWorks\\tests\\IndiaWorks.Application.Tests\\E04\\ImplementTests.cs.bak3",
    "C:\\Projects\\IndiaWorks\\tests\\IndiaWorks.Application.Tests\\E12\\ApplyTests.cs",
    "C:\\Projects\\IndiaWorks\\tests\\IndiaWorks.Application.Tests\\E12\\Apply\\ApplyTests.cs",
    "C:\\Projects\\IndiaWorks\\tests\\IndiaWorks.Application.Tests\\IndiaWorks.Application.Tests.csproj"
  ],
  "verification": [
    "566e7b1e0a0d: cwd=C:\\Projects\\IndiaWorks; argv=['C:\\\\Program Files\\\\dotnet\\\\dotnet.EXE', 'test', 'tests/IndiaWorks.Application.Tests/IndiaWorks.Application.Tests.csproj', '-c', 'Release', '--filter', 'FullyQualifiedName~ApplyTests']; exit=0; ACs=['AC1', 'AC2', 'AC3', 'AC4', 'AC5', 'AC6', 'AC7', 'AC8', 'AC9']; output=verification/566e7b1e0a0d.log",
    "AC1: Promotion boost applied after eligibility checks and capped per product.",
    "AC2: Authorized actor and valid dependency state verified.",
    "AC3: Soft mismatch returns warning while allowing application.",
    "AC4: Hard credential missing blocks application creation.",
    "AC5: Duplicate application returns deterministic conflict without second record.",
    "AC6: Job closed before submit returns JOB_NOT_OPEN.",
    "AC7: No new parallel domain concepts introduced.",
    "AC8: Relevant automated tests pass cleanly.",
    "AC9: No forbidden secret or PII logged."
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
