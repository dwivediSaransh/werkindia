# IW8-279 — .NET 11 migration evidence

Owner explicitly authorized this local migration across seven repositories. SDK **11.0.101** and .NET/ASP.NET Core runtime **11.0.1** are installed. All active application targets in this repository are `net11.0`; no runtime compatibility fallback to .NET 10 was introduced.

## Changes

Align SDK selection, target frameworks, direct runtime-dependent paths, active CI and applicable runtime images. Keep package security auditing, existing assertions, original coding work and production gates. No schema/API/event contract changes and no deployment.

- `.hermes/backlog-index.json`
- `Directory.Build.props`
- `Directory.Packages.props`
- `README.md`
- `global.json`
- `src/backend/IndiaWorks.Api/IndiaWorks.Api.csproj`
- `src/backend/IndiaWorks.Application/IndiaWorks.Application.csproj`
- `src/backend/IndiaWorks.Contracts/IndiaWorks.Contracts.csproj`
- `src/backend/IndiaWorks.Domain/IndiaWorks.Domain.csproj`
- `src/backend/IndiaWorks.Infrastructure/IndiaWorks.Infrastructure.csproj`
- `src/backend/IndiaWorks.Workers/IndiaWorks.Workers.csproj`
- `tests/IndiaWorks.Application.Tests/IndiaWorks.Application.Tests.csproj`
- `tests/IndiaWorks.ArchitectureTests/IndiaWorks.ArchitectureTests.csproj`
- `tests/IndiaWorks.Domain.Tests/IndiaWorks.Domain.Tests.csproj`
- `tests/IndiaWorks.IntegrationTests/Database/SqlServerContainerFixture.cs`
- `tests/IndiaWorks.IntegrationTests/IndiaWorks.IntegrationTests.csproj`

## Verification

- Build: PASS, zero warnings/errors.
- Tests: Earlier net11.0 build passed; initial test run exposed old Testcontainers 4.0 generated-regex failure. Updated testcontainers to 4.17.0, migrated image constructor, and aligned ASP.NET test host/configuration packages to 11.0.1. Final solution build PASS with zero warnings/errors. Final tests: 708 domain + 786 application + 1 architecture = 1495 PASS. SQL/GraphQL integration run aborted after 60 seconds inactivity; not passing evidence.
- Original untracked files checked against saved SHA256 values; no unrelated source deleted.
- Local output logs remain under `.git/agent-tmp/`, not the product source or the dated DiskInventory folder.

## Remaining gates

Real isolated SQL/container integration and exact-head review remain required. No provider or production access.

Independent acceptance is pending. This evidence does not self-approve delivery or authorize publishing, provider changes or production deployment. Retain older machine runtimes until installed-application dependencies have been reviewed; this source migration alone does not prove they are unused.

## Rollback

Revert the scoped migration commit through review; original branch `codex/iw8-028-firebase-mobile-otp` and original revision `403a09faedcbe374482c88daf8d7f8e1634fbb85` remain unchanged. Do not reset or clean another owner's files.

## Canonical qualification follow-up

The focused branch starts at canonical main. Selected IW8-278 signed-actor and isolated SQL fixture repairs were reused from their preserved commit; the Firebase feature remains excluded. Application 768, domain 708 and architecture 1 checks pass. Full LocalDB integration returned 565 pass and two obsolete release-GO document assertions; all four corrected release-hold checks pass on rerun. The 2,044-check combined coverage has no skips. The production NO GO decision and missing human sign-offs remain unchanged. Owner explicitly requested self-review for this integration; no independent review is claimed.
