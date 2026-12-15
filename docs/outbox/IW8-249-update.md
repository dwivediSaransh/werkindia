# IW8-249: Expose job moderation queue GraphQL operations

Sprint: Sprint 13
Outcome: DONE

IW8-249 implemented as E13 GraphQL slice (ExposeQueries.cs JobModerationQueue query; ImplementMutations.cs ApproveJobModeration/RejectJobModeration/SuspendJobModeration; Types/ node-edge-connection; application service JobModerationQueueService reusing IW8-108 IJobModerationReviewRepository and IW8-248 IAdminAuthorizationPolicy/IAdminAuditStore; integration tests ExposeGraphQLTests.cs). Verification: dotnet build IndiaWorks.slnx -c Release exit 0 (proof 0d7decf7ca16); dotnet test IndiaWorks.slnx -c Release --no-build --filter FullyQualifiedName~IndiaWorks.IntegrationTests.GraphQL.E13 exit 0 with 21/21 passed (proof 6312a8f0f74b).

```json
{
  "story_id": "IW8-249",
  "outcome": "DONE",
  "summary": "IW8-249 implemented as E13 GraphQL slice (ExposeQueries.cs JobModerationQueue query; ImplementMutations.cs ApproveJobModeration/RejectJobModeration/SuspendJobModeration; Types/ node-edge-connection; application service JobModerationQueueService reusing IW8-108 IJobModerationReviewRepository and IW8-248 IAdminAuthorizationPolicy/IAdminAuditStore; integration tests ExposeGraphQLTests.cs). Verification: dotnet build IndiaWorks.slnx -c Release exit 0 (proof 0d7decf7ca16); dotnet test IndiaWorks.slnx -c Release --no-build --filter FullyQualifiedName~IndiaWorks.IntegrationTests.GraphQL.E13 exit 0 with 21/21 passed (proof 6312a8f0f74b).",
  "files_changed": [
    "C:\\Projects\\IndiaWorks\\docs\\backlog\\IndiaWorks_Master_Backlog.csv",
    "C:\\Projects\\IndiaWorks\\docs\\outbox\\IW8-241-update.md",
    "C:\\Projects\\IndiaWorks\\docs\\outbox\\IW8-253-update.md",
    "C:\\Projects\\IndiaWorks\\docs\\outbox\\IW8-258-update.md",
    "C:\\Projects\\IndiaWorks\\docs\\sprints\\Sprint_12\\backlog.csv",
    "C:\\Projects\\IndiaWorks\\docs\\sprints\\Sprint_13\\backlog.csv",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Api\\GraphQL\\E13\\ExposeQueries.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Api\\GraphQL\\E13\\ImplementMutations.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Api\\GraphQL\\E13\\Types\\JobModerationDecisionInput.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Api\\GraphQL\\E13\\Types\\JobModerationDecisionResult.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Api\\GraphQL\\E13\\Types\\JobModerationQueueConnection.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Api\\GraphQL\\E13\\Types\\JobModerationQueueEdge.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Api\\GraphQL\\E13\\Types\\JobModerationQueueNode.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Api\\Program.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Application\\DependencyInjection.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Application\\Features\\E13\\Add\\IJobModerationReviewRepository.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Application\\Features\\E13\\Queue\\JobModerationDecisionInput.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Application\\Features\\E13\\Queue\\JobModerationDecisionResult.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Application\\Features\\E13\\Queue\\JobModerationQueueConnection.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Application\\Features\\E13\\Queue\\JobModerationQueueEdge.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Application\\Features\\E13\\Queue\\JobModerationQueueNode.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Application\\Features\\E13\\Queue\\JobModerationQueueService.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Application\\Features\\E13\\Queue\\PageInfoDto.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Infrastructure\\Persistence\\Repositories\\E13\\EfJobModerationReviewRepository.cs",
    "C:\\Projects\\IndiaWorks\\src\\web\\src\\app\\features\\admin\\admin.routes.ts",
    "C:\\Projects\\IndiaWorks\\src\\web\\src\\app\\features\\admin\\build-admin-plan-and-entitlement-configuration-ui\\admin-plan-and-entitlement-configuration.component.spec.ts",
    "C:\\Projects\\IndiaWorks\\src\\web\\src\\app\\features\\admin\\build-admin-plan-and-entitlement-configuration-ui\\admin-plan-and-entitlement-configuration.component.ts",
    "C:\\Projects\\IndiaWorks\\src\\web\\src\\app\\features\\candidate\\build-marketplace-reports-and-block-review-ui\\marketplace-reports-and-block-review.component.spec.ts",
    "C:\\Projects\\IndiaWorks\\src\\web\\src\\app\\features\\candidate\\build-marketplace-reports-and-block-review-ui\\marketplace-reports-and-block-review.component.ts",
    "C:\\Projects\\IndiaWorks\\src\\web\\src\\app\\features\\candidate\\candidate.routes.ts",
    "C:\\Projects\\IndiaWorks\\src\\web\\src\\app\\features\\employer\\build-add-on-purchase-ui\\add-on.service.ts",
    "C:\\Projects\\IndiaWorks\\src\\web\\src\\app\\features\\employer\\build-add-on-purchase-ui\\build-add-on-purchase-ui.component.spec.ts",
    "C:\\Projects\\IndiaWorks\\src\\web\\src\\app\\features\\employer\\build-add-on-purchase-ui\\build-add-on-purchase-ui.component.ts",
    "C:\\Projects\\IndiaWorks\\src\\web\\src\\app\\features\\employer\\employer.routes.ts",
    "C:\\Projects\\IndiaWorks\\tests\\IndiaWorks.Application.Tests\\E05\\ImplementTests.cs",
    "C:\\Projects\\IndiaWorks\\tests\\IndiaWorks.Application.Tests\\E13\\AddTests.cs",
    "C:\\Projects\\IndiaWorks\\tests\\IndiaWorks.IntegrationTests\\GraphQL\\E05\\ExposeGraphQLTests.cs",
    "C:\\Projects\\IndiaWorks\\tests\\IndiaWorks.IntegrationTests\\GraphQL\\E13\\ExposeGraphQLTests.cs"
  ],
  "verification": [
    "0d7decf7ca16: cwd=C:\\Projects\\IndiaWorks; argv=['C:\\\\Program Files\\\\dotnet\\\\dotnet.EXE', 'build', 'IndiaWorks.slnx', '-c', 'Release']; exit=0; ACs=['AC2']; output=verification/0d7decf7ca16.log",
    "6312a8f0f74b: cwd=C:\\Projects\\IndiaWorks; argv=['C:\\\\Program Files\\\\dotnet\\\\dotnet.EXE', 'test', 'IndiaWorks.slnx', '-c', 'Release', '--no-build', '--filter', 'FullyQualifiedName~IndiaWorks.IntegrationTests.GraphQL.E13']; exit=0; ACs=['AC1', 'AC3', 'AC4', 'AC5']; output=verification/6312a8f0f74b.log",
    "AC1: ExposeGraphQLTests.cs JobModerationQueue_ListsPendingReviews + ApproveJobModeration_HappyPath_ReturnsSuccessAndPersistsApproved, RejectJobModeration_HappyPath_ReturnsSuccessAndPersistsRejected, SuspendJobModeration_HappyPath_ReturnsSuccessAndPersistsSuspended all passed (21/21 E13 integration tests, proof 6312a8f0f74b).",
    "AC2: dotnet build IndiaWorks.slnx -c Release exit 0 (proof 0d7decf7ca16); GraphQL slice reuses IW8-108 IJobModerationReviewRepository and IW8-248 IAdminAuthorizationPolicy/IAdminAuditStore; no new domain concept/table/API operation.",
    "AC3: Stable codes VALIDATION_FAILED/REASON_REQUIRED/JOB_POSTING_NOT_FOUND/ROLE_NOT_ALLOWED asserted in E13 integration tests (proof 6312a8f0f74b).",
    "AC4: 21/21 E13 integration tests passed (happy path plus edge cases: unauthenticated, no admin role, missing reason, job not found) (proof 6312a8f0f74b).",
    "AC5: Code inspection of JobModerationQueueService.cs log statements (lines 87-213): only masked identifiers (MaskUserId lines 224-226, MaskGuid), job-posting GUIDs, ModerationStatus, enum decision values, error codes; no OTP/JWT/payment/Aadhaar/PAN/raw contact. Audit records written after SaveChangesAsync (lines 199-209), never logged. GraphQL resolvers (ExposeQueries.cs, ImplementMutations.cs) return DTOs only."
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
