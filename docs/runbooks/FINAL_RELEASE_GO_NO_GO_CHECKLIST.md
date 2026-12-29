# IndiaWorks Final UAT Defect Triage & Release Go/No-Go Gate

Evaluation date: 25 December 2026 (Asia/Calcutta).

**Production decision: NO GO. Public staging is available for controlled E2E testing.**

The earlier October release approval in this document was unsupported by the reopened canonical backlog and has been withdrawn. There is no human product, security or production release sign-off recorded here. The master backlog remains the status authority; test counts do not certify all story acceptance criteria.

## Release triage and sign-off — 29 December 2026

**Decision for the current release candidates: NO GO.** The merge order is #2, #4, #3. These checks evaluated pull request candidates on an isolated runner. Any production activation must independently verify the merged protected `main` commit, artifact provenance, target readiness and rollback receipt.

### Checked candidates

| Candidate tested | Windows LocalDB integration | Other automated checks | Required check |
| --- | --- | --- | --- |
| [PR #2 · f7060e8](https://github.com/dwivediSaransh/werkindia/actions/runs/52515320801) | 565 passed, 2 failed, 0 skipped | 1,477 backend unit/architecture checks, frontend and backlog passed | Failed |
| [PR #4 · abea343](https://github.com/dwivediSaransh/werkindia/actions/runs/52515510320) | 565 passed, 2 failed, 0 skipped | 1,477 backend unit/architecture checks, frontend and backlog passed | Failed |
| [PR #3 · e1a99b0](https://github.com/dwivediSaransh/werkindia/actions/runs/52515578293) | 573 passed, 2 failed, 0 skipped | 1,495 backend unit/architecture checks, frontend and backlog passed | Failed |

The two failures are `ReleaseGateChecklist_Exists_And_Records_Go_Decision` and `DefectTriage_Validates_Zero_Sev1_And_Zero_Sev2_Bugs`. Both assertions match protected `main` at `eb2631adad7712d986070c8444043c1eefe51706`. The workflow runs `dotnet test IndiaWorks.slnx --configuration Release --no-build` without filters. Earlier Ubuntu runner failures were not reproduced on Windows.

### P0 Acceptance Criteria Pass Rate

The [canonical backlog](../backlog/IndiaWorks_Master_Backlog.csv) records 220 DONE and 44 open P0 stories on #2 and #4. On #3 it records 219 DONE and 45 open (39 TODO, one IN PROGRESS and five BLOCKED). These are ledger status counts. A verified P0 acceptance pass rate for the release is still pending. Product and QA must reconcile the launch scope against each P0 acceptance criterion, record current evidence and resolve unsatisfied launch requirements. Keep the ledger authoritative.

### Defect Triage & Severity Matrix

| Item | Disposition and evidence | Closure evidence |
| --- | --- | --- |
| Marketplace regression (IW8-170 / IW8-274) | Open. A fresh Chromium diagnostic using the PR #3 frontend and test trees finished with 7 passed, 23 failed and 0 skipped out of 30 tests. Twelve failures refer to legacy mobile field selectors. Other failures affect applicant, interview, offer and team UI expectations. A failed browser test can reflect a stale fixture or a product defect, so the 23 failures are not a Sev2 count. The run used loopback with unmatched API calls returning HTTP 503 and Angular client rendering for the loopback host. It did not validate live providers, SSR host configuration or the Firefox and WebKit projects. | Passing browser evidence for candidate login, filter and application, and employer posting, review, five unlocks, sixth paywall, subscription, paid unlock and interview/offer. Update obsolete expectations to approved UI contracts, fix confirmed product defects and rerun the required browser coverage. |
| Employer invitation acceptance (IW8-043 / IW8-057 / IW8-059) | Open UI wiring gap. The API implements invitation acceptance, but Angular has no invitee acceptance route. The owner-facing management screen is at `/employer/team-invitation`. Confirm severity against the approved launch scope before counting it. | An invitee can follow the supported link, authenticate, accept and receive the correct membership. Verify invalid, expired and revoked invitations and role restrictions. |
| Candidate and employer mobile onboarding (IW8-028 / IW8-033) | Open launch blocker. Firebase verification passed through a test provider adapter. Real project configuration and HTTPS/SMS delivery are unverified. PR #2 and #4 do not contain the Firebase changes. | Staging evidence for consent, reCAPTCHA, delivery to approved test recipients, token exchange, session reuse and retry, and denied invalid/revoked/Admin attempts. Use the Firebase setup procedure in PR #3. |
| Live payment and fulfillment | Open qualification gap with potential paywall impact. SQL tests cover quote, capture concurrency and idempotence. There is no live transaction receipt, provider webhook receipt or live activation proof. Unavailable add-on/cancellation and unapproved prices remain scope items for Product. | Operator-approved verification of the priced checkout, captured payment, authenticated provider webhook delivery, correct entitlement and replay behavior. Record redacted receipts and any approved launch exclusions. |
| Admin policy, audit and release operations (IW8-248 / IW8-277) | Open. Controlled Admin and audit checks passed earlier. IW8-248 remains IN PROGRESS and target/rollback qualification is incomplete. Historical migration and backup checks do not certify this candidate's activation. | Accepted Admin policy/audit evidence and a qualified non-production run through migration, API, web and worker checks plus restore/rollback. Repeat artifact identity, smoke and rollback verification for the actual protected `main` build before activation. |

Sev1 covers data loss, outage and broken paywall. Sev2 covers core flow regression and authorization flaws. The defect record is incomplete, so **zero unresolved Sev1 or Sev2 defects is unverified**. The GitHub issue list had no open non-PR issues at review time. Closure requires reviewed defect IDs or evidence, an agreed severity and a passing retest for each confirmed defect. Evidence gaps remain open even where product severity is pending.

The local diagnostic used `npm run build` in `src/web` and `node node_modules/@playwright/test/cli.js test --project=chromium --workers=3 --retries=0 --reporter=json --timeout=20000 --global-timeout=300000` in `e2e`, with `INDIAWORKS_E2E_BASE_URL` on loopback and the frontend/test trees checked against `e1a99b0`. It exited 1. The raw browser report is retained outside source control.

### Formal Sign-Offs

Each authorized role records the candidate commit(s), decision, date, role and a link to its approval and supporting evidence. Record approver identity in the approved access-controlled record. All rows are pending on the current evidence.

| Role | Approval to record |
| --- | --- |
| Product Lead | Confirm the Jobleu launch scope for candidates and clients in Malad, Mumbai, the driver and domestic-helper workflows, pricing/paywall behavior and any explicitly approved exclusions. Attest that P0 launch acceptance is evidenced and that no required behavior is deferred without a recorded product decision. |
| Technical Lead | Confirm the reviewed PR sequence, complete build/SQL/frontend verification, migration compatibility, backup and rollback procedure, and readiness of the API, web and worker on the qualified target. Record the separate activation prerequisites for the eventual protected `main` build. |
| Security & Privacy Officer | Confirm Admin authorization and audit, tenant isolation, candidate consent/discoverability/block enforcement, credential and contact redaction, approved OTP configuration and provider data handling. Cite the positive and denial evidence. |
| QA / Automation Lead | Confirm P0 coverage, full marketplace browser regression, provider test receipts, disposition of every open finding and retests establishing zero open Sev1 and Sev2 defects. Cite the test runs and defect triage record. |

The owner can confirm the launch scope now and identify the authorized approvers for the four roles. Confirming scope leaves the decision at NO GO while these items are open. A production go decision should be recorded only after the prerequisite evidence and role approvals are complete. Once recorded, rerun `Jobleu release verification` on the updated #2 candidate, then on #4 and #3 against the new `main` after each preceding merge. The existing protections and exact production source rule apply throughout.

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
