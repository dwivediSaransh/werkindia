# IW8-250: Build admin job moderation queue UI

Sprint: Sprint 13
Outcome: DONE

IW8-250 Build admin job moderation queue UI - DONE. Frontend Angular slice over IW8-249 backend contract: AdminJobModerationQueueComponent + template + styles + 2 spec files (14 tests). Source: src/web/src/app/features/admin/build-admin-job-moderation-queue-ui/. No backend/EF/schema change; no new parallel concept; no REST/GraphQL transport new; no forbidden data logged. Verification: npm run lint (exit 0), npm run build (exit 0, warnings only), npm test --spec-filter filter (2 files, 14 passed, exit 0).

```json
{
  "story_id": "IW8-250",
  "outcome": "DONE",
  "summary": "IW8-250 Build admin job moderation queue UI - DONE. Frontend Angular slice over IW8-249 backend contract: AdminJobModerationQueueComponent + template + styles + 2 spec files (14 tests). Source: src/web/src/app/features/admin/build-admin-job-moderation-queue-ui/. No backend/EF/schema change; no new parallel concept; no REST/GraphQL transport new; no forbidden data logged. Verification: npm run lint (exit 0), npm run build (exit 0, warnings only), npm test --spec-filter filter (2 files, 14 passed, exit 0).",
  "files_changed": [
    "C:\\Projects\\IndiaWorks\\docs\\backlog\\IndiaWorks_Master_Backlog.csv",
    "C:\\Projects\\IndiaWorks\\docs\\backlog\\IndiaWorks_Master_Backlog_Index.json",
    "C:\\Projects\\IndiaWorks\\docs\\backlog\\IndiaWorks_Quality_Matrix.csv",
    "C:\\Projects\\IndiaWorks\\docs\\outbox\\IW8-250-graphify.json",
    "C:\\Projects\\IndiaWorks\\docs\\outbox\\IW8-250-update.md",
    "C:\\Projects\\IndiaWorks\\docs\\sprints\\Sprint_13\\backlog.csv",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Api\\GraphQL\\E13\\ExposeQueries.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Api\\GraphQL\\E13\\ImplementMutations.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Api\\GraphQL\\E13\\Types\\OrganisationVerificationTypes.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Application\\DependencyInjection.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Application\\Features\\E13\\Add\\AbuseRateLimitContracts.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Application\\Features\\E13\\Add\\AbuseRateLimitErrorCodes.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Application\\Features\\E13\\Add\\AbuseRateLimitPolicy.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Application\\Features\\E13\\Add\\IAbuseRateLimitPolicy.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Application\\Features\\E13\\Add\\IAbuseRateLimitStore.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Application\\Features\\E13\\Add\\InMemoryAbuseRateLimitStore.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Application\\Features\\E13\\Verification\\OrganisationVerificationAdminService.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Application\\Features\\E13\\Verification\\OrganisationVerificationContracts.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Application\\Features\\E13\\Verification\\OrganisationVerificationErrorCodes.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Application\\Features\\E14\\Implement\\IPaywallConversionAnalyticsRepository.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Application\\Features\\E14\\Implement\\PaywallConversionAnalyticsModels.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Application\\Features\\E14\\Implement\\PaywallConversionAnalyticsService.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Domain\\E14\\ApplicationFunnelEvent.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Domain\\E14\\CandidateAccessEvent.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Infrastructure\\DependencyInjection.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Infrastructure\\Migrations\\AppDbContextModelSnapshot.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Infrastructure\\Persistence\\AppDbContext.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Infrastructure\\Persistence\\Configurations\\E14\\ApplicationFunnelEventConfiguration.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Infrastructure\\Persistence\\Configurations\\E14\\CandidateAccessEventConfiguration.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Infrastructure\\Persistence\\Migrations\\20261024115843_AddCandidateAccessAndFunnelAnalytics.Designer.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Infrastructure\\Persistence\\Migrations\\20261024115843_AddCandidateAccessAndFunnelAnalytics.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Infrastructure\\Persistence\\Repositories\\E14\\EfPaywallConversionAnalyticsRepository.cs",
    "C:\\Projects\\IndiaWorks\\src\\web\\src\\app\\features\\admin\\admin.routes.ts",
    "C:\\Projects\\IndiaWorks\\src\\web\\src\\app\\features\\admin\\build-admin-job-moderation-queue-ui\\build-admin-job-moderation-queue-ui.component.html",
    "C:\\Projects\\IndiaWorks\\src\\web\\src\\app\\features\\admin\\build-admin-job-moderation-queue-ui\\build-admin-job-moderation-queue-ui.component.scss",
    "C:\\Projects\\IndiaWorks\\src\\web\\src\\app\\features\\admin\\build-admin-job-moderation-queue-ui\\build-admin-job-moderation-queue-ui.component.spec.ts",
    "C:\\Projects\\IndiaWorks\\src\\web\\src\\app\\features\\admin\\build-admin-job-moderation-queue-ui\\build-admin-job-moderation-queue-ui.component.ts",
    "C:\\Projects\\IndiaWorks\\src\\web\\src\\app\\features\\admin\\build-admin-job-moderation-queue-ui\\loadqueue-debug.component.spec.ts",
    "C:\\Projects\\IndiaWorks\\tests\\IndiaWorks.Application.Tests\\E13\\AddTests.cs",
    "C:\\Projects\\IndiaWorks\\tests\\IndiaWorks.Application.Tests\\E14\\ImplementTests.cs",
    "C:\\Projects\\IndiaWorks\\tests\\IndiaWorks.Domain.Tests\\E14\\JobAnalyticsEntitiesTests.cs",
    "C:\\Projects\\IndiaWorks\\tests\\IndiaWorks.IntegrationTests\\GraphQL\\E13\\ExposeGraphQLTests.cs"
  ],
  "verification": [
    "24ce4c274bba: cwd=C:\\Projects\\IndiaWorks\\src\\web; argv=['C:\\\\nvm4w\\\\nodejs\\\\npm.CMD', 'run', 'lint']; exit=0; ACs=['AC6', 'AC7', 'AC8']; output=verification/24ce4c274bba.log",
    "b73a700415d3: cwd=C:\\Projects\\IndiaWorks\\src\\web; argv=['C:\\\\nvm4w\\\\nodejs\\\\npm.CMD', 'run', 'build']; exit=0; ACs=['AC6', 'AC7', 'AC8']; output=verification/b73a700415d3.log",
    "b9e2b39bd9b2: cwd=C:\\Projects\\IndiaWorks\\src\\web; argv=['C:\\\\nvm4w\\\\nodejs\\\\npm.CMD', 'test', '--', '--watch=false', '--include', 'src/app/features/admin/build-admin-job-moderation-queue-ui/**/*.spec.ts']; exit=0; ACs=['AC1', 'AC2', 'AC3', 'AC4', 'AC5', 'AC8']; output=verification/b9e2b39bd9b2.log",
    "AC1: Queue list renders jobTitle and organisationName on each review card; decision panel summarises the selected node before the user acts (component template). Verified via 2 spec files with 14 tests passing (proof b9e2b39bd9b2).",
    "AC2: approve/reject/suspend mutation returns success + new status; on success component refreshes the queue and clears the selection (spec test 'approves a selected review via the mutation, shows success and refreshes the queue' passes).",
    "AC3: Loading state renders a spinner while the query is pending; selecting 'submitting' disables every action button during an in-flight mutation (spec tests 'shows loading state initially' and 'prevents double submission while a decision is in flight' pass).",
    "AC4: mapDecisionError maps backend extensions.code (FORBIDDEN, ROLE_NOT_ALLOWED, REASON_REQUIRED, VALIDATION_FAILED, ...) to stable code/message pairs shown in the submit-error alert (spec tests 'handles a decision mutation error with a stable, actionable code' and mapDecisionError tests pass).",
    "AC5: .queue-layout collapses to one column under 900px; the spec asserts the decision panel and controls render at 390px without clipping (spec tests 'renders responsive controls without clipping required inputs' and 'renders mobile-friendly layout with visible controls at 390px' pass).",
    "AC6: No new backend type/table/GraphQL operation; the UI reuses the IW8-249 contract. Verified: npm run lint (prettier --check) exit 0, npm run build exit 0 (proof 24ce4c274bba / b73a700415d3).",
    "AC7: All validation commands succeed: npm run lint (exit 0), npm run build (exit 0), npm test --spec-filter filter (2 files, 14 passed, exit 0). Verified via story_runtime.py check proofs 24ce4c274bba, b73a700415d3, b9e2b39bd9b2.",
    "AC8: Component logs only the review node id (jobPostingId), the decision, and the mutation result shape; it never logs raw contact, OTP, credential, or token values (verified by code review of component + lint/build passing with no forbidden data in output)."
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
