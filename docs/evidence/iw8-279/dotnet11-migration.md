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

## 4. Dependency prerequisites

Owner-authorized .NET 11 migration; retain existing IW8-278 signed-identity/isolated-SQL repair contracts and the protected-main production-source rule. PR #2 must integrate before this toolchain PR, and Firebase PR #3 follows it. No provider activation or new pipeline is part of this work. Existing dependencies and release acceptance remain authoritative.

## 9. Detailed implementation sequence

1. Verify remote refs and preserve the existing PR branches and source history.
2. Merge PR #2 into this review branch; keep the .NET 11-compatible Testcontainers constructor and explicit local-only LocalDB allowlist.
3. Regenerate monitoring views from the merged master ledger rather than selecting one conflicting generated file.
4. Preserve the original production GO/sign-off and zero-critical-defect tests. NO GO-document tests supplement those gates; they cannot replace them.
5. Build and run the focused release checks, record exact results, and retain BLOCKED if required checks fail or have no producer.
6. Update review evidence and pass the normal protected-branch merge process; never post an unsupported successful release status.

## 14. Required test matrix

| Check | Command / contract | Required outcome |
| --- | --- | --- |
| Build | `dotnet build IndiaWorks.slnx -c Release --no-restore` | Zero compile errors |
| Approval and defect evidence | `dotnet test tests/IndiaWorks.IntegrationTests -c Release --no-build --filter FullyQualifiedName~FinalUatReleaseGoNoGoGateTests` | Original approval/zero-defect assertions remain enabled; missing evidence must fail |
| Relational isolation | Focused GraphQL/auth/seed tests with an explicitly selected local SQL instance | Real disposable SQL, signed actors, no production fallback |
| Ledger integrity | `python cron/validate_working_set.py` and `python -m unittest discover -s cron/tests` | No ledger/package errors and no test failures |
| Production activation | Required check producer, approval and canonical artifact qualification | BLOCKED until all required evidence exists |

## PR reconciliation review

The original two release assertions were replaced in commit 12432ce. This reconciliation restores them verbatim from canonical main while retaining the new hold assertions as additional checks. Earlier statements calling the original checks obsolete or claiming complete passing qualification are superseded: these are distinct release requirements, and the owner forbids bypassing failing checks. No pipeline has been enabled. The GitHub connector cannot inspect administrator-only protection details (403); public PR metadata and commit statuses remain readable.

Reconciliation validation: `dotnet build IndiaWorks.slnx -c Release --no-restore` passed with zero warnings/errors. `dotnet test tests/IndiaWorks.IntegrationTests -c Release --no-restore --filter "FullyQualifiedName~FinalUatReleaseGoNoGoGateTests|FullyQualifiedName~Rest.E01|FullyQualifiedName~ExposeEndpointTests|FullyQualifiedName~Security.ProductionSecurityIntegrationTests|FullyQualifiedName~Security.SecurityLogRedactionTests"` returned 33 passed / two original release gates failed / zero skipped, 35 total, using explicit local LocalDB. Both original release-test method bodies were compared verbatim with canonical main and match. Nine cron tests and working-set validation pass after repairing this package's required headings. The full suite and browser marketplace qualification were not repeated; the two known failing release gates already prohibit release. No successful required status was fabricated. Logs: `.git/agent-tmp/pr-reconcile-build.log` and `pr-reconcile-focused.log` (local only).

## Final gate-source correction

The supplementary NO GO-only assertions would contradict an approved GO decision when combined with the original gates. The entire `FinalUatReleaseGoNoGoGateTests.cs` file is therefore restored byte-for-byte from canonical main, not merely its original two methods. PR #4 no longer changes any production gate assertions. The earlier supplemental-test design and its passing count are superseded as final-source evidence. Production NO GO and all real approval/defect requirements remain unchanged; no valid release evidence has been supplied to clear them. This correction removes the toolchain PR's gate replacement rather than manufacturing a successful result.

## Final combined Firebase/toolchain reconciliation

Final combined reconciliation on code commit 192dc4900258c8e65bf5f3aeea5f605c80d4c3a5: bounded-worker Release integration-project build passed with zero warnings/errors; final auth/security/release filter returned 39 passed / two original approval/zero-critical-defect gates failed / zero skipped, 41 total (TRX .git/agent-tmp/pr3-final-results/final-focused.trx). Earlier combined business-source verification passed application 786, domain 708 and architecture 1 tests; only gate-test source/metadata changed afterward. Entire release-gate Git blob equals main b0d0399093ed8bbc67d93b323e02c605c04ec9cf. Frontend tree equals the previously verified 403a09f tree; fresh Angular verification passed all 651 tests across 78 files with one test worker and a 4096 MB heap. Interrupted/stale-source and worker-exit frontend attempts are invalidated, not passing evidence. Full marketplace E2E and a successful required CI producer remain absent.

Final command: `dotnet build tests/IndiaWorks.IntegrationTests -c Release --no-restore -m:1 -nr:false`, then `dotnet test tests/IndiaWorks.IntegrationTests -c Release --no-build --filter "FullyQualifiedName~FinalUatReleaseGoNoGoGateTests|FullyQualifiedName~Rest.E01|FullyQualifiedName~ExposeEndpointTests|FullyQualifiedName~Security.ProductionSecurityIntegrationTests|FullyQualifiedName~Security.SecurityLogRedactionTests"`. Local SQL is explicitly `(localdb)\MSSQLLocalDB`; missing infrastructure fails closed. All PRs target protected main in intended order #2 -> #4 -> #3. No production/provider/pipeline activation, main merge, fake sign-off or successful release status.

Final frontend command (no test filters/exclusions): `NG_BUILD_MAX_WORKERS=1 NODE_OPTIONS=--max-old-space-size=4096 npm test -- --watch=false --runner-config=<temporary runner file>`, run from `src/web`. The operator-local runner file contains only `export default { test: { maxWorkers: 1, pool: 'forks' } };`, reducing the existing two-worker setting to one without changing the test environment, Angular TestBed setup or assertions. All 651 tests in 78 files pass; the earlier worker-exit run is not a pass. Log: `.git/agent-tmp/pr3-single-worker-web.log`.

Final review outcome remains HOLD. Main is unchanged at eb2631adad7712d986070c8444043c1eefe51706; PR #2 has a failed required release status, and the reconciled PR heads lack a successful exact-head producer. Local results cannot replace actual release approval/zero-critical-defect evidence or qualify live Firebase/payment/marketplace behavior. No PR or production activation is claimed.

## Hosted canonical verification on 30 December 2026

The .NET migration from PR #4 is an ancestor of protected main at
`c5a50431d961ceea0736d2f67e0733985b2ab753`. All ten tracked .NET projects and the
shared build target are on `net11.0`. The local installation includes the .NET and
ASP.NET Core 11.0.1 runtimes. The prior rollout notes above describe earlier
revisions.

[GitHub Actions run 52702622054](https://github.com/dwivediSaransh/werkindia/actions/runs/52702622054)
selected SDK 11.0.101, started isolated Windows SQL Server LocalDB, and completed
restore and build. It passed 709 domain, 790 application, one architecture and
590 integration tests with no skips. The original production approval and
zero-critical-defect checks were the two integration failures. Frontend and
backlog validation passed. The canonical bundle job was skipped and the run
produced no deployment artifact. The migration has been integrated and the
release remains on hold for the required evidence.

## Toolchain acceptance on 31 December 2026

PR #4 is integrated. All ten tracked project files and the shared build target use
`net11.0`. The repository selects SDK 11.0.101, and the local .NET and ASP.NET
Core runtimes and both pinned release-sandbox runtime images use 11.0.1.

- Protected main `49a23571da1c89e9220bde03802385985633f36d` passed the required
  technical check in [run 52902558641](https://github.com/dwivediSaransh/werkindia/actions/runs/52902558641).
  Restore and Release build succeeded. Windows LocalDB verification finished with
  718 domain, 810 application, one architecture, and 614 integration tests
  passed, with zero skipped. The run also passed Docker packaging and the SQL
  migration and recovery rehearsal.
- PR #41 retained the same toolchain, backend, integration test, workflow and
  sandbox sources. Its [required run 52903988944](https://github.com/dwivediSaransh/werkindia/actions/runs/52903988944)
  selected SDK 11.0.101 and passed the same test counts before merge.

The toolchain migration acceptance is complete. Production qualification in
run 52902558641 failed the required GO and zero-open-Sev1/Sev2 assertions and
published no deployment bundle. Those approval and deployment requirements
remain tracked in IW8-278 and IW8-280.
