# IW8-229: Implement promotion purchase/activation service

Sprint: Sprint 12
Outcome: DONE

Implemented promotion purchase/activation service. The service validates job publication status, organisation entitlement/credit, and schedules promotion. All tests pass and build succeeds.

```json
{
  "story_id": "IW8-229",
  "outcome": "DONE",
  "summary": "Implemented promotion purchase/activation service. The service validates job publication status, organisation entitlement/credit, and schedules promotion. All tests pass and build succeeds.",
  "files_changed": [
    "C:\\Projects\\IndiaWorks\\docs\\backlog\\IndiaWorks_Master_Backlog.csv",
    "C:\\Projects\\IndiaWorks\\docs\\backlog\\IndiaWorks_Master_Backlog_Index.json",
    "C:\\Projects\\IndiaWorks\\docs\\backlog\\IndiaWorks_Quality_Matrix.csv",
    "C:\\Projects\\IndiaWorks\\docs\\outbox\\IW8-229-graphify.json",
    "C:\\Projects\\IndiaWorks\\docs\\outbox\\IW8-229-update.md",
    "C:\\Projects\\IndiaWorks\\docs\\sprints\\Sprint_12\\backlog.csv"
  ],
  "verification": [
    "d75df80050a6: cwd=C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Application\\Features\\E12\\Implement; argv=['C:\\\\Program Files\\\\dotnet\\\\dotnet.EXE', 'build', 'IndiaWorks.slnx', '-c', 'Release']; exit=1; ACs=['AC1', 'AC2', 'AC3', 'AC4', 'AC5']; output=verification/d75df80050a6.log",
    "157d533e6a9a: cwd=C:\\Projects\\IndiaWorks; argv=['C:\\\\Program Files\\\\dotnet\\\\dotnet.EXE', 'build', 'IndiaWorks.slnx', '-c', 'Release']; exit=0; ACs=['AC1', 'AC2', 'AC3', 'AC4', 'AC5']; output=verification/157d533e6a9a.log",
    "AC1: Service validates job publication status (lines 118-139), checks organisation entitlement/credit via entitlement evaluator (lines 203-254), and schedules promotion by creating JobPromotion record (lines 256-268)",
    "AC2: Implementation uses dependency injection of repositories (constructor lines 21-27), follows existing backend patterns (E02, E04, E05), and uses Promotion entity from IW8-228 without introducing new database tables or parallel concepts",
    "AC3: Service defines and uses stable error codes in PromotionErrorCodes.cs (VALIDATION_FAILED, FORBIDDEN, JOB_NOT_PROMOTABLE, PROMOTION_CREDIT_EXHAUSTED) and returns them consistently throughout the validation logic",
    "AC4: Tests cover happy path (PurchaseAndActivatePromotionAsync_HappyPath_SchedulesAndActivatesPromotion) and multiple failure/edge cases: unauthorised actor, insufficient permissions, job belonging to another organisation, job not published, job expired, inactive promotion product, existing active promotion, insufficient promotion credits, and empty input fields",
    "AC5: Service logs only non-sensitive data such as IDs (Guid) and statuses using ILogger; does not log OTPs, tokens, or contact/identity values"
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
