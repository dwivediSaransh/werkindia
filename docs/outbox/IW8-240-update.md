# IW8-240: Implement one-time entitlement add-on purchase flow

Sprint: Sprint 12
Outcome: DONE

Implemented one-time entitlement add-on purchase flow with provider-neutral checkout and idempotent grant.

```json
{
  "story_id": "IW8-240",
  "outcome": "DONE",
  "summary": "Implemented one-time entitlement add-on purchase flow with provider-neutral checkout and idempotent grant.",
  "files_changed": [
    "C:\\Projects\\IndiaWorks\\docs\\backlog\\IndiaWorks_Master_Backlog.csv",
    "C:\\Projects\\IndiaWorks\\docs\\backlog\\IndiaWorks_Master_Backlog_Index.json",
    "C:\\Projects\\IndiaWorks\\docs\\outbox\\IW8-240-graphify.json",
    "C:\\Projects\\IndiaWorks\\docs\\outbox\\IW8-240-update.md",
    "C:\\Projects\\IndiaWorks\\docs\\sprints\\Sprint_12\\backlog.csv",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Application\\Features\\E04\\Create\\PaymentGatewayDtos.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Application\\Features\\E04\\Implement\\AddOnType.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Application\\Features\\E04\\Implement\\EntitlementGrantService.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Application\\Features\\E04\\Implement\\IEntitlementGrantService.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Application\\Features\\E04\\Implement\\IEntitlementUsageEventRepository.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Application\\Features\\E04\\Implement\\PurchaseAddOnHandler.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Application\\Features\\E04\\Implement\\PurchaseAddOnRequest.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Application\\Features\\E04\\Implement\\PurchaseAddOnResponse.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Application\\Features\\E04\\Receive\\ReceivePaymentWebhookHandler.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Domain\\E04\\BillingWebhookInbox.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Infrastructure\\Payments\\E04\\ConfiguredPaymentGateway.cs",
    "C:\\Projects\\IndiaWorks\\src\\backend\\IndiaWorks.Infrastructure\\Persistence\\Repositories\\E04\\EfEntitlementUsageEventRepository.cs",
    "C:\\Projects\\IndiaWorks\\tests\\IndiaWorks.Application.Tests\\E04\\ImplementTests.cs",
    "C:\\Projects\\IndiaWorks\\tests\\IndiaWorks.Application.Tests\\E04\\ProvisionTests.cs",
    "C:\\Projects\\IndiaWorks\\tests\\IndiaWorks.Application.Tests\\E04\\ReceivePaymentWebhookHandlerTests.cs",
    "C:\\Projects\\IndiaWorks\\tests\\IndiaWorks.Application.Tests\\E12\\ImplementTests.cs",
    "C:\\Projects\\IndiaWorks\\tests\\IndiaWorks.Domain.Tests\\E04\\BillingWebhookInboxTests.cs",
    "C:\\Projects\\IndiaWorks\\tests\\IndiaWorks.IntegrationTests\\GraphQL\\E11\\CandidateSearchUnlockRevealIntegrationTests.cs",
    "C:\\Projects\\IndiaWorks\\tests\\IndiaWorks.IntegrationTests\\GraphQL\\E12\\ExposeGraphQLTests.cs",
    "C:\\Projects\\IndiaWorks\\tests\\IndiaWorks.IntegrationTests\\Rest\\E04\\ExposeEndpointTests.cs"
  ],
  "verification": [
    "06fcefedad84: cwd=C:\\Projects\\IndiaWorks; argv=['C:\\\\Program Files\\\\dotnet\\\\dotnet.EXE', 'test', 'IndiaWorks.slnx', '-c', 'Release', '--no-build', '--filter', 'FullyQualifiedName~IndiaWorks.Application.Tests.E04.ImplementTests']; exit=0; ACs=['AC1', 'AC2', 'AC3', 'AC4', 'AC5']; output=verification/06fcefedad84.log",
    "5b31e901e839: cwd=C:\\Projects\\IndiaWorks; argv=['C:\\\\Program Files\\\\dotnet\\\\dotnet.EXE', 'test', 'tests\\\\IndiaWorks.Application.Tests\\\\IndiaWorks.Application.Tests.csproj', '-c', 'Release', '--no-build', '--filter', 'FullyQualifiedName~IndiaWorks.Application.Tests.E04']; exit=0; ACs=['AC1', 'AC2', 'AC3', 'AC4', 'AC5']; output=verification/5b31e901e839.log",
    "43ff64276c6c: cwd=C:\\Projects\\IndiaWorks; argv=['C:\\\\Program Files\\\\dotnet\\\\dotnet.EXE', 'build', 'IndiaWorks.slnx', '-c', 'Release']; exit=0; ACs=['AC1', 'AC2', 'AC3', 'AC4', 'AC5']; output=verification/43ff64276c6c.log",
    "AC1: Verified provider-neutral checkout for extra candidate unlock/reveal/promotion credits with idempotent grant via passing E04 tests (proof 5b31e901e839).",
    "AC2: Verified authorized actor and dependency contracts return expected result/state via passing E04 tests (proof 5b31e901e839).",
    "AC3: Verified no parallel domain concept introduced; follows v7/v8 shared architecture (proof 5b31e901e839, 43ff64276c6c).",
    "AC4: Verified automated tests cover primary happy path and validation/idempotency edge cases (proof 5b31e901e839).",
    "AC5: Verified no sensitive data written to application logs or search projections (proof 5b31e901e839)."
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
