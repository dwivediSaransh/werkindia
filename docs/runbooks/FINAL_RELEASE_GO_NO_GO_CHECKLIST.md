# IndiaWorks Final UAT Defect Triage & Release Go/No-Go Gate

Evaluation date: 25 December 2026 (Asia/Calcutta).

**Production decision: NO GO. Public staging is available for controlled E2E testing.**

The earlier October release approval in this document was unsupported by the reopened canonical backlog and has been withdrawn. There is no human product, security or production release sign-off recorded here. The master backlog remains the status authority; test counts do not certify all story acceptance criteria.

## Current Jobleu launch qualification

The owner requested `jobleu.com` readiness for candidate recruitment and client enquiries, initially for driver and domestic-helper hiring in Malad, Mumbai. Public onboarding must use mobile OTP; the owner selected Firebase phone authentication. Integration is prepared on a separate review branch; a Firebase project, protected runtime configuration and real HTTPS/SMS qualification are still pending. See [Firebase setup](../implementation/FIREBASE_PHONE_AUTH_SETUP.md). Clean canonical commit `eb2631adad7712d986070c8444043c1eefe51706` builds, its frontend has 637 passing tests, and disposable SQL validation confirms all 78 migrations with no model drift. The server has the exact same 78 migration IDs; its database backup passed checksum verification.

Production activation remains blocked. The original canonical baseline had **147 failed / 358 passed / 62 skipped** integration tests and two high frontend production-dependency findings. Canonical `main` is now protected: the `Jobleu release verification` status is required on an up-to-date pull request, including for administrators; stale reviews are dismissed, conversations must be resolved, and force pushes/deletion are disabled. The remediation branch has 565 passing integration tests and two blocking approval/defect gates, with zero skipped tests. It is not an activation source. The focused registration/publication/application/Admin E2E passes but does not override these holds. Staging OTP/employer email remain recipient-restricted and therefore do not establish public onboarding readiness. Candidate artifacts are explicitly unqualified and inactive. See the newest Jobleu section in `PRODUCTION_DEPLOYMENT_SMOKE_TEST_CHECKLIST.md` for commands, provenance, backup and target details.

The dependency correction is prepared on a feature branch for review/merge and new canonical qualification. No production domain, provider switch, migration approval, pipeline activation or advertising campaign is approved by passing a subset of tests.

## Historical verification during the November continuation

- `git fetch origin` and `git rev-list --left-right --count HEAD...origin/main`: local HEAD was 80 commits ahead and zero behind before this continuation; unrelated work was preserved.
- `dotnet build IndiaWorks.slnx -c Release --no-restore`: passed with zero warnings/errors.
- `dotnet test tests/IndiaWorks.Domain.Tests -c Release --no-build`: 706 passed.
- `dotnet test tests/IndiaWorks.Application.Tests -c Release --no-build`: 768 passed.
- `cd src/web; npm test -- --watch=false`: 636 passed in 76 files. Angular must initialize TestBed; invoking Vitest directly is not a valid substitute.
- `cd src/web; npm run build`: passed; existing initial bundle and component style budget warnings remain.
- `cd src/web; npm run lint`: passed after formatting the affected auth, profile and publication files.
- `C:/Deploy/indiaworks-20261122/tools/dotnet-ef.exe migrations script --idempotent --no-build --configuration Release --project src/backend/IndiaWorks.Infrastructure --startup-project src/backend/IndiaWorks.Api`: generated the complete migration script. The disposable SQL verification applied it twice.
- `INDIAWORKS_VERIFY_PUBLICATION=true INDIAWORKS_VERIFY_APPLICATION_EMAIL=true INDIAWORKS_VERIFY_ADMIN=true node scripts/verify-registration.cjs C:/Deploy/indiaworks-20261122/resume-release/api`: passed registration, identity binding, wrong/replayed OTP, tenant isolation, database pricing, free-posting limits, application duplicate suppression, durable employer notification, unprovisioned Admin denial, fresh provisioned Admin OTP sign-in, ordinary-session denial and SQL audit persistence.
- Real SQL concurrency coverage in `PaymentCheckoutStoreTests` passed: simultaneous checkout claims share one quote; duplicate capture processing creates one transaction; a later price version preserves the original quote.

Evidence is retained outside the repository under `C:/Deploy/indiaworks-20261122/resume-*.log`. Provider credentials, OTPs, payment payloads and raw contacts must not be copied into this document.

## Open gates

- Recorded-commit integration verification completed on `03f1596d78a4e42e7e66cb7723fdb08623f3665a`: **565 passed / 2 failed / 0 skipped**. The remaining failures are the unchanged approval and zero-critical-defect gates, so this is a failed release producer. Tests now use signed actors and explicit memberships, isolated local SQL or Testcontainers, migrations instead of EnsureCreated, current migration metadata, and server-owned account registration. All 62 hard-coded SQL/seed skips have been removed. The two original release-approval tests remain unchanged and blocking while this document records NO GO. An intermediate run with an edited approval-test implementation is invalidated as release evidence; it cannot authorize merging or activation.
- Live payment capture, provider webhook registration/delivery and purchased-plan activation have not been verified with a real transaction. An application callback or redirect cannot activate a plan. The billing page independently re-fetches capture status before fulfillment.
- Add-on checkout/cancellation and unspecified annual/add-on prices remain unavailable; there is no approved substitute price.
- Remaining reopened stories and direct dependency acceptance criteria must be verified against the canonical ledger. IW8-248 remains IN PROGRESS; IW8-278 is BLOCKED on these release prerequisites.
- Full marketplace browser regression remains unqualified. The attempted Playwright run failed on an obsolete candidate phone selector and preview job-card/drawer expectations. Its team and invitation-accept URLs also do not match implemented application routes. The run was stopped after collecting those failures, not reported as passed or skipped. Restore coverage against approved contracts and resolve missing dependency contracts before release.
- Operational release checks, product acceptance and human production sign-offs remain required.

## Runtime contracts

Admin access requires the Admin persona in the signed token plus an operator-managed `IndiaWorks:Security:PlatformAdminUserIds` allowlist. Ordinary Candidate/Employer sessions do not gain Admin privileges by allowlisting alone. Admin sign-in uses a fresh OTP and a one-hour session; persona switching cannot elevate to Admin. Privileged operations write durable audit attempts before execution and persist outcomes; inability to write the pre-execution audit prevents execution.

Pricing uses immutable database plan versions: one first job posting for one month, then a paid plan; a second posting requires payment. Promotional Starter is INR 99/month with its existing ten-active-job limit. Checkout stores a server quote, provider correlation and capture outcome; no card data or raw provider payload is stored. Explicit live-mode credentials were authorized in the previous chat; missing configuration fails closed.

Deployment observations and rollback evidence belong in `PRODUCTION_DEPLOYMENT_SMOKE_TEST_CHECKLIST.md`. Passing staging checks does not change this production NO GO decision.
