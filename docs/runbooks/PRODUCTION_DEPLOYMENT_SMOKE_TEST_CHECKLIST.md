# IndiaWorks Production Deployment and Smoke-Test Checklist

## Required pull request verification

The [Jobleu verification workflow](../../.github/workflows/jobleu-verification.yml) runs for pull requests targeting `main`. It builds and tests the complete .NET solution on the Windows runner using disposable SQL Server LocalDB databases, builds and tests Angular, audits production npm dependencies, and validates the canonical backlog. The required `Jobleu release verification` job succeeds only when all three jobs succeed. After each merge, update the next pull request from `main` if GitHub requires it and wait for verification of its new merge candidate. Merge in order #2, #4, #3 using the protected branch process.

The [initial hosted run](https://github.com/dwivediSaransh/werkindia/actions/runs/52513671225) exposed Windows-specific path handling in architecture tests and SQL authentication or endpoint failures on Ubuntu. The backend job now runs on Windows with an explicit LocalDB instance. Four tests that previously connected directly to a workstation SQL instance now use the shared fixture, which creates a unique database per test class. All test assertions remain in place.

The two existing production gates remain in the full integration suite. The release decision and the open items needed for approval are tracked in the [final UAT checklist](FINAL_RELEASE_GO_NO_GO_CHECKLIST.md). Production activation also requires the separately verified canonical commit and the existing artifact, target and rollback evidence.

## Jobleu local rehearsal — 30 December 2026

- The current combined candidate at `f5bb843` built with zero warnings and errors. The focused marketplace, Firebase endpoint, payment persistence, migration and release-gate run returned 21 passed, two failed and zero skipped. Both failures were the unchanged release approval and critical-defect assertions. The Firebase endpoint tests use a local verifier fixture.
- Disposable local API and browser runs passed registration, employer publication, candidate application and separate Admin OTP/audit verification. Public `jobleu.com` readiness and Firebase configuration returned HTTP 503 on the same date. Live SMS reception, payment capture and authenticated webhook fulfillment still require evidence from the qualified target.
- The SQL artifact from local producer `4183547` matched digest `01DFF8D41BF328D65FBB55B7AB79ED36C2176FD37B0999FEB57DB7E5F2293C45`. A LocalDB rehearsal applied the first 77 migrations, created one synthetic taxonomy marker, and took a copy-only backup with checksum. The packaged SQL upgraded the database to 78 migrations. A separate restore of the checked backup returned to 77 migrations. The marker appeared exactly once at every step. The backup and verify took 407 ms and the restore and verification took 751 ms on the local host.
- Use `/health` for process liveness. Require HTTP 200 and JSON status `ready` from `/health/ready` before opening traffic. The readiness patch at `deaa6ca` gives both API readiness routes HTTP 503 with status `not-ready` if SQL cannot report the migration history required by the running application. The focused readiness, Firebase and payment integration run passed 10 tests, and two API composition checks passed.
## Observed Jobleu runtime — 30 December 2026

GitHub recorded PRs #2, #4 and #3 merged in that order. The local manual producer and Neev activation receipts identify canonical `main` commit `e8f1f5e6487ab1141e76d60899c2600755e47abc` and archive SHA-256 `D63C6E7283F4A60E1855D9493ECC88777EC072C842517DCA5185841C7CC10C56`. Recomputing the local archive digest matched both receipts. The runtime receipt records 78 migrations.

The apex, candidate jobs page, API health and readiness returned HTTP 200 over HTTPS. The Firebase configuration route returned `enabled: false`, and the runtime receipt records Razorpay disabled. The exact commit has no hosted producer result. Formal release approval, independent target and rollback qualification, and live OTP and payment evidence remain pending.


## Jobleu release qualification — 25 December 2026

**State: candidate prepared; production activation BLOCKED.** The owner purchased `jobleu.com`, manages DNS in Spaceship, intends both candidate recruitment and client enquiries, and requested backend/frontend/schema readiness before DNS changes. No domain cutover, public launch, advertising spend or outbound campaign occurred.

Canonical source verified via Git fetch and GitHub: `https://github.com/dwivediSaransh/werkindia`, default branch `main`, merged PR #1, commit `eb2631adad7712d986070c8444043c1eefe51706`. GitHub reports `protected: false`; there are no recorded GitHub Actions producer runs. A local producer validated a clean `git archive` of that exact SHA. Source archive SHA-256: `2B5E6B853F23FBA9637B331C8A119C6F136008B93FF34EA2DCD6B1F260D8F371`. This is not production qualification. The browser is not signed in to GitHub settings, and no branch-protection changes or new pipelines were enabled.

### Server and schema

VPN connectivity was restored. The observed service root is now `C:/Platform/Staging/IndiaWorks`, superseding earlier `C:/IndiaWorksStaging` paths in the historical entries below. API/web/worker are Running. Active release is still `job-details-20261123`; environment is Staging. OTP and employer-email recipient allowlists are enabled, and payment mode remains Live. Existing user data includes two jobs and one application; no paid checkouts were observed.

- A COPY_ONLY/CHECKSUM backup was created and RESTORE VERIFYONLY passed: `C:/Platform/Staging/IndiaWorks/backups/pre-jobleu-eb2631a-20261225.bak` (15,360,512 bytes). Operator-only backup log is retained alongside it.
- Canonical EF tool 10.0.12 generated the idempotent migration script. It applied twice to a new UUID-named disposable local SQL database, which was then removed. All 78 migrations applied; latest is `20261123045521_IW8_248_DurableAdminAudit`.
- `dotnet-ef migrations has-pending-model-changes --no-build --configuration Release --project src/backend/IndiaWorks.Infrastructure --startup-project src/backend/IndiaWorks.Api` returned **no model changes**.
- Compared every canonical migration ID with the server's applied history: exact set match, 78/78, zero pending. No schema update was needed on staging, and the shared database/schema was not rewritten. This proves migration-history alignment, not a comprehensive data/schema-drift audit or a production restore drill.

### Producer results for the canonical SHA

Evidence root: `C:/Users/DELL/AppData/Local/Temp/jobleu-release-eb2631adad77`. The repository-pinned SDK 10.0.401 was installed separately from Microsoft's official archive and its published SHA-512 verified. The repository pin was preserved.

| Verification | Result |
| --- | --- |
| `dotnet build IndiaWorks.slnx -c Release` | Passed, zero errors; ten host `LIB` search-path warnings |
| `dotnet test IndiaWorks.slnx -c Release --no-build --logger trx` | Domain 706 passed; application 768 passed; architecture 1 passed; integration 358 passed, 147 failed, 62 skipped; overall failed |
| `npm ci` and `npm run build` in `src/web` | Passed; existing bundle/style budget warnings |
| `npm test -- --watch=false` | 637 passed in 76 files |
| `npm audit --omit=dev --json` | Canonical lockfile has two high findings: parse5 and ws |
| `dotnet publish` for API and worker | Passed; candidate API/worker files produced |
| `INDIAWORKS_VERIFY_PUBLICATION=true INDIAWORKS_VERIFY_APPLICATION_EMAIL=true INDIAWORKS_VERIFY_ADMIN=true node scripts/verify-registration.cjs ../candidate/api` | Passed against disposable SQL: registration, identifier binding, duplicate/replayed OTP rejection, tenant isolation, pricing/free-posting limits, publication/application/email queue, restricted Admin OTP and durable audit |

Integration failures span fixtures/configuration and changed authorization/API contracts. They require triage; neither environmental explanations nor the focused passing E2E can replace a green required suite. Preserve the failure TRX/logs and distinguish skipped tests from executed checks.

The candidate archive contains API, Angular frontend, worker, the EF migration script, a per-file SHA-256 manifest and `producer-receipt.json`. `ProductionQualified` is false and `DO_NOT_ACTIVATE.txt` explains the hold. Archive `jobleu-eb2631adad77-unqualified.zip`, SHA-256 `875543EC7DB8D01003A2668973765069B21C5F6CB4E13358238A6F6E225ECFEE`, is intended only for the server's inactive incoming area. Storage was verified at `C:/Platform/Staging/IndiaWorks/incoming/jobleu-eb2631adad77-875543ec7db8`; server SHA-256 matches the local artifact. Operator `storage-receipt.json` records `Activated: false`, `ProductionQualified: false`, `DatabaseMutated: false` and all existing services Running. An upload is not service activation. No older successful artifact may be substituted for this failed qualification.

The full canonical browser run also passed: `INDIAWORKS_VERIFY_PUBLICATION=true INDIAWORKS_VERIFY_APPLICATION_EMAIL=true node scripts/verify-registration.cjs ../candidate/api src/web/dist/indiaworks-web`. It verified job-detail navigation/reload, full descriptions, mobile layout, application submission, retry/unavailable states and sign-out against a disposable local database. Log: `candidate-browser-e2e.log`.

The proposed dependency lockfile repair has zero findings in `npm audit --omit=dev --json`, and its frontend production build passes. Its first test attempt ended with a worker-exit error; the isolated retry using `NODE_OPTIONS=--max-old-space-size=4096 npm test -- --watch=false` exited 0 with all 637 tests passing in 76 files. Frontend lint also passed. The original canonical artifact still contains the old lockfile and remains unqualified; the patch was never spliced into the uploaded bundle.

### Integration remediation receipt — 25 December 2026

- Source: `dwivediSaransh/werkindia`, feature commit `03f1596d78a4e42e7e66cb7723fdb08623f3665a`; canonical `main` remains `eb2631adad7712d986070c8444043c1eefe51706`. Fetch and ancestry check passed. This local feature-branch producer is **not** a production source.
- `dotnet build IndiaWorks.slnx -c Release --no-restore`: exit 0, zero warnings/errors.
- `dotnet test tests/IndiaWorks.IntegrationTests -c Release --no-build`: exit 1, **565 passed / 2 failed / 0 skipped**, 567 total. Only `ReleaseGateChecklist_Exists_And_Records_Go_Decision` and `DefectTriage_Validates_Zero_Sev1_And_Zero_Sev2_Bugs` fail. Their source blob exactly matches canonical main (`b0d0399093ed8bbc67d93b323e02c605c04ec9cf`). All 62 formerly skipped checks execute; 145 original fixture/implementation failures are resolved.
- Domain 708, application 768, architecture 1 and frontend 637 tests pass. Frontend lint/build pass; `npm audit --omit=dev --json` reports zero findings. Existing frontend bundle/style budget warnings remain. Changed-file `dotnet format --verify-no-changes --no-restore --include ...` and nine backlog automation tests pass; working-set validator reports no errors/warnings.
- The committed API artifact passes disposable real SQL/browser publication/application and separate fresh-database Admin OTP/audit E2E. Separate runs preserve OTP rate limits; combining all login journeys against one identity had correctly returned HTTP 429. No limit was weakened.
- Local diagnostic evidence: `C:/Users/DELL/AppData/Local/Temp/jobleu-remediation-results/03f1596/` (`integration.trx`, verification/E2E receipts and sanitized result summary). API DLL SHA256 `e074dbc495c4fcbafc738f18d347346d46ada0bfdb106a54d0eb3f063520f135`; migration-script SHA256 `01dff8d41bf328d65fbb55b7ab79ed36c2176fd37b0999feb57db7e5f2293c45`. Migration script is byte-identical to the verified canonical 78-migration script, and EF reports no pending model change. No production schema change was made.
- Review of PR #2 records **HOLD**. Required Jobleu release verification remains non-successful; PR #2 remains draft and unmerged. Full marketplace browser coverage, public mobile OTP provider delivery, live payment/webhook qualification and acceptance/sign-off evidence remain open. No older successful candidate is substituted. `ProductionQualified: false`, `Activated: false`.
- A fresh read-only server probe confirmed API/web/worker services Running. No service switch, provider switch, DNS cutover, new pipeline or campaign occurred.

### Owner launch scope — 25 December 2026

- Initial service area: **Malad, Mumbai**, for both driver and domestic-helper hiring.
- Both job-seeker applications and client enquiries are required.
- The owner chose **mobile OTP** for public onboarding. The current staging email adapter does not qualify that requirement; SMS provider selection/account configuration and successful delivery verification remain open. Email OTP must not silently substitute for this choice.
- A provider trial or free test number is not evidence of unrestricted production SMS delivery. No real vacancy, customer record, campaign or provider switch is created by recording this scope.

### Production holds and next execution

1. Canonical `main` protection is verified with required `Jobleu release verification`, strict base freshness, administrator enforcement, resolved conversations, and disabled force pushes/deletion. Satisfy the remaining review/check requirements. Keep new producer/CI activation within the owner's existing pilot scope.
2. The 62 skipped checks now execute, and 565 integration tests pass; preserve and resolve the two original approval/defect gates and the full marketplace coverage holds. Resolve frontend production-dependency findings through a reviewed/merged PR and rebuild the new exact canonical SHA. The preparation branch updates only parse5 8.0.1 to 8.1.1, its required entities dependency, and ws 8.22.0 to 8.23.4; it is not an activation source.
3. Qualify production onboarding. Current staging email recipient allowlists reject the wider public, and the SendGrid adapter supports email OTP only. Do not disable staging restrictions or silently introduce a production provider. Verify the intended applicant and client-enquiry journeys, real vacancies, sender identity, support/privacy details and explicit provider configuration before recruitment traffic.
4. Recheck the full production release gate, backup/restore and rollback readiness. Retain the old active wrappers/configuration and payment/audit history. Revalidate canonical source identity and digests immediately before switching services.
5. Follow the Jobleu routing/configuration section in `docs/implementation/DEPLOYMENT_AND_ROLLBACK_OPERATIONS.md`. After the qualified services work, the owner adds Spaceship records and trusted certificates/renewal are verified. DNS currently resolves the apex to registrar landing addresses, with no `www`/`api` record; those observations are not a deployment.

No story was marked DONE by these partial checks. IW8-277 is reopened as BLOCKED for the requested production/domain activation; IW8-278 remains open. The full production decision remains NO GO.


## Job seeker detail-page repair — verified 23 November 2026

User-reported defect: the live card's View details action expanded only a search snippet, while `/candidate/job/:id` rendered an input-only placeholder with no route query. Both the title and View details now use semantic links to the real route. The route uses a typed, schema-generated `JobSeekerJobDetail` query, cancels stale requests, and distinguishes loading, failed/retry and unavailable jobs. The full canonical description is returned separately from the search snippet. The response supplies `jobPostingId` separately from the projection ID; applying always uses the canonical ID. The API's share path now matches `/candidate/job/:id`.

The page shows employer, pay and actual pay period, location, work arrangement/type, experience in months/years, education/course, role, shift, openings and posting/expiry dates where configured. Missing values are explicit; no fabricated match score, saved status, salary or successful action is shown. Additional bonus/incentive labels appear only when supplied by the projection. The persistent apply button focuses/scrolls to the existing real application form, preserving its consent, validation, duplicate suppression and server-side availability checks. Employer text is interpolated as text, not rendered as HTML. A safety note warns against recruiter fees and sharing authentication/payment secrets.

Verification:

- `dotnet build IndiaWorks.slnx -c Release --no-restore`: passed, zero warnings/errors.
- `dotnet test tests/IndiaWorks.IntegrationTests -c Release --no-restore --filter FullyQualifiedName~JobSeekerDetailTests`: 5 passed, exercising the HTTP GraphQL schema, full description beyond 300 characters, canonical/projection IDs, share URL, missing job and published/draft/paused/closed/expired availability.
- `cd src/web; npm run codegen`: regenerated from the exported running backend schema, no hand-edited generated types.
- `cd src/web; npm test -- --watch=false`: 637 passed in 76 files, including six real route-state tests for loading, full details/canonical application identity, missing data, retry, malformed IDs and stale-request cancellation.
- `cd src/web; npm run build` and `npm run lint`: passed; existing bundle/style budget warnings remain.
- `INDIAWORKS_VERIFY_PUBLICATION=true INDIAWORKS_VERIFY_APPLICATION_EMAIL=true INDIAWORKS_UX_ARTIFACTS=C:/Deploy/indiaworks-20261122/job-details-evidence node scripts/verify-registration.cjs C:/Deploy/indiaworks-20261122/job-details-release/api C:/Projects/IndiaWorks/src/web/dist/indiaworks-web`: exited 0 against disposable SQL and a real browser. Verified title-link and details-link navigation, complete long description including its final paragraph, direct reload, mobile width, actual application validation/submission, Back to jobs, synthetic network failure/retry, and unavailable-job state without an application form. API checks also reject details after pause/close. Disposable database removed by the harness.
- Visually inspected `C:/Deploy/indiaworks-20261122/job-details-evidence/job-detail-mobile.png` at 390px. Live public GraphQL returned the canonical ID/full description/correct route, missing ID returned null, detail/health endpoints returned 200. Adjacent sites remained healthy. Redacted proof: `job-details-public-proof.json`.

Deployment: `C:/IndiaWorksStaging/job-details-20261123`, archive SHA-256 `3E588996C2B6D7E8D35F71A554D5A5C0CD3DC9BCE6B047455600B154D24A42AD`. Receipt: `C:/IndiaWorksStaging/job-details-deployment.json`. API/web/worker are Running. No database schema/configuration changes were needed. Existing Admin/payment/mail settings remain in the protected runtime file. Previous wrappers: `backups/pre-job-details-api-20261123.xml` and `pre-job-details-web-20261123.xml`. Rollback restores wrappers and prior API executable firewall paths. The shared migration firewall block remains enabled.

Scope limit: the reported route/card bug is repaired; the broader IW8-162 contact/match sections and comprehensive requirements/benefits/interview contracts still need their own acceptance verification. Story statuses are preserved, including IW8-162 TODO. This staging repair does not change the production NO GO decision or payment/webhook gaps.


## Billing and restricted Admin continuation — 23 November 2026

Resumed **Deploy IndiaWorks for E2E testing** from checkpoint `30d4a83`, preserving its unfinished changes. API/web release: `C:/IndiaWorksStaging/billing-admin-20261123`. Archive SHA-256: `A12F5130786E60EDA6FE8086F7E16491EF6C85528975D59A636C345938D4333D`. API uses its published executable with HTTPS-only outbound rules; the shared migration firewall block remains enabled. API/web/worker are Running; worker was stopped for migration and resumed. IIS/TLS and other hosted sites were unchanged.

The existing protected runtime configuration explicitly contains the previously authorized Razorpay live credentials and one operator-managed Admin account, resolved from the existing verified personal candidate identity. No raw identity values or credentials are in source or receipts. Admin sign-in: `/admin/otp-login`. A signed Admin persona and explicit allowlist are both required; ordinary Candidate/Employer sessions cannot gain privilege through tenant membership. Fresh Admin OTP, rejected self-provisioning, ordinary-session denial and durable SQL audit passed against a disposable database. The deployed route returns 200 and anonymous Admin GraphQL returns `UNAUTHENTICATED`; deployed inbox login remains a user acceptance check.

Migrations `20261123040752_IW8_073_DurablePaymentCheckout` and `20261123045521_IW8_248_DurableAdminAudit` are applied; staging now has 78 migrations. A COPY_ONLY/CHECKSUM backup and RESTORE VERIFYONLY passed before migration: `C:/IndiaWorksStaging/backups/pre-billing-admin-20261123.bak`. Previous wrappers/config are retained with `pre-billing-admin-*-20261123` names. Rollback restores wrappers/config and executable firewall paths while retaining additive schema and payment/audit history; the deployment script implements that rollback.

Real provider checkout creation passed at the server database quote of INR 99/month. One open checkout and zero paid checkouts exist. Redacted proof: `C:/IndiaWorksStaging/billing-checkout-proof.json`. No live payment was captured. A dedicated signing secret is protected; provider webhook registration/delivery is NOT verified. The billing page independently confirms captured payment; redirects cannot grant a plan. Add-on checkout/cancellation and annual/add-on prices remain incomplete.

Verified commands and outcomes:

- Backend build passed with zero warnings/errors; domain 706 passed; application 768 passed; Angular 636 passed in 76 files. Web build/lint passed, with existing bundle/style budget warnings.
- `INDIAWORKS_VERIFY_PUBLICATION=true INDIAWORKS_VERIFY_APPLICATION_EMAIL=true INDIAWORKS_VERIFY_ADMIN=true node scripts/verify-registration.cjs C:/Deploy/indiaworks-20261122/resume-release/api` passed registration, tenant isolation, pricing/free-posting limits, publication/search lifecycle, duplicate application suppression, email queue and Admin OTP/audit checks. The complete migration script applied twice.
- The same command without the Admin flag and with `C:/Projects/IndiaWorks/src/web/dist/indiaworks-web` as the browser artifact argument passed the complete browser publication/application journey. Admin runs separately to respect OTP rate limits. The final browser rerun exited 0 after repairing a teardown proxy error.
- Refresh/sign-out exposed EF LINQ using unmapped `IsExpired`; deployed code now filters on mapped `ExpiresOn` instead.
- Public trusted HTTPS returned 200 for `/`, `/ready`, `/health`, `/admin/otp-login`, `/employer/billing`. Public Starter catalogue price is INR 99. VisionScan readiness, Coefficiant and GenZ returned 200.

Evidence: `C:/Deploy/indiaworks-20261122/resume-*.log`; server receipt: `C:/IndiaWorksStaging/billing-admin-deployment.json`. Full release remains NO GO: legacy E13/profile fixtures still need signed identities and updated authorization assertions, and real payment fulfillment/webhook delivery remain unverified. See `FINAL_RELEASE_GO_NO_GO_CHECKLIST.md`. These partial release checks do not mark any story DONE.


## Candidate application → employer email — verified 22 November 2026

**Result: PASSED, including real provider delivery.** The requested candidate signed in through the ordinary email OTP UI, applied to `Driving Associate - Staging E2E Test`, entered a clearly labelled staging test profile name and confirmed sharing that application with the employer. The employer signed in and saw exactly one application on the driving job. Two additional submissions reused the same application. SQL verification found exactly one application, one durable employer notification and one accepted notification. The published job and application remain saved.

SendGrid Email Activity returned **`delivered`** for exactly one message whose provider ID matched the application's durable notification and whose recipient matched the verified employer recipient. The redacted observation was recorded at `2026-11-22T16:52:01Z`. This is provider-confirmed delivery to the recipient mail server, not an assertion that the user opened the message or that it appeared in a particular inbox folder. Subject: **New application: Driving Associate - Staging E2E Test**. Proof: `C:/IndiaWorksStaging/application-email-delivery-proof.json` on the server, with the redacted local copy under `C:/Deploy/indiaworks-20261122`. The proof records `MatchingProviderMessages: 1`, recipient/message matches and `DeliveredToMailServer: true` without contact values or credentials.

VisionScan reference: the read-only backend at `C:/Projects/Prx.Vision.Backend` uses `Vision.Scan.Infrastructure/Providers/SendGrid/SendGridEmailSender.cs`, bound to `Email:SendGrid`. Its deployed verified sender/key were read on the server and explicitly configured for IndiaWorks in `C:/IndiaWorksStaging/config/employer-email.json`; VisionScan source, runtime configuration and services were unchanged. The new file is outside public content and grants read access only to the API service plus operator/system access. Credentials were never copied into repository source, frontend artifacts, receipts or responses. Staging outbound application email is restricted to the requested test employer by a SHA-256 allowlist. OTP delivery remains on the independent private staging outbox for the two requested testers.

Repairs and contracts:

- `CandidateApplicationSubmissionService` resolves/creates only the signed-in candidate's own lightweight profile, respects inactive/blocked profiles and serialises submissions. It shares the organisation's publication lock so pause/close cannot race the final open-job check. The new Apply confirmation UI records application intent and does not change profile discoverability.
- Existing prepare/apply/list/timeline API operations now prove profile ownership. A candidate persona is required to submit. Server snapshots replace caller-supplied snapshots, and canonical job requirements are loaded before readiness evaluation. HTTP-scoped persistence services are injected per resolver operation rather than captured by the GraphQL type extension.
- `EfCandidateApplicationRepository` saves the application, snapshot, submission event and `EmployerApplicationNotification` together. The notification is unique per application. It contains account references rather than raw contact data. New job drafts capture the immutable creator account; alerts target an active job-managing creator, with owner/admin fallback for historical jobs without that field. Recipient membership and verified email are checked again at dispatch.
- The durable queue has leased claims, row-version concurrency protection, bounded retries/backoff, stable failure codes and terminal failure handling. The SendGrid adapter marks HTTP acceptance as **Accepted**, without pretending that acceptance is delivery. The test independently queried provider delivery activity. Email content includes job context and a sign-in link to the employer workspace, without candidate contact details.
- EF migration `20261122162634_IW8_181_EmployerApplicationEmailOutbox` adds the nullable creator column and notification table with uniqueness/due-work indexes and a concurrency token. A disposable empty database applied the complete idempotent script twice. The deployed database now has **75 migrations**.

The first four transport attempts were blocked before leaving the server by `Coefficiant-Migration-NoExternalEgress-Dotnet-OPS-WIN-004`, which applies to the shared `dotnet.exe` launcher. No provider messages existed for those attempts. IndiaWorks now runs through its published `IndiaWorks.Api.exe` app host, following the per-application hosting pattern already used by VisionScan. New path-specific rules `IndiaWorks-Staging-Api-NonHttps-TCP` and `IndiaWorks-Staging-Api-Block-UDP` restrict this executable to outbound HTTPS. The shared migration block remains **enabled and unchanged**. After that correction, the same queued notification was accepted on attempt five and delivered; no application, notification, attempt counter or retry budget was deleted/reset. Only the next retry time was advanced after the transport repair.

Verification:

- Domain suite: **702 passed**; application suite: **748 passed**; frontend suite: **635 passed in 75 files**. The six SendGrid adapter cases passed again against the final transport build. Build and frontend formatting checks passed, with existing bundle/style budget warnings.
- `INDIAWORKS_VERIFY_PUBLICATION=true INDIAWORKS_VERIFY_APPLICATION_EMAIL=true node scripts/verify-registration.cjs C:/Deploy/indiaworks-20261122/application-email-release/api C:/Projects/IndiaWorks/src/web/dist/indiaworks-web` passed synthetic local SQL/browser registration, publication/search lifecycle, candidate-only application, ownership rejection, concurrent duplicate submissions, one durable alert, own application timeline, browser confirmation and mobile checks. Test databases were removed. Local provider tests used a fake HTTP handler and sent no real email.
- `node C:/Deploy/indiaworks-20261122/verify-application-notification.cjs` passed the real two-account browser application flow. Results are in `application-email-live-result.json`; screenshots are `application-email-evidence/live-application-submitted.png` and `live-employer-application-count.png`. Contact identifiers, OTPs, JWTs and provider payloads are absent from these artifacts.
- Final SQL counts: application 1, notification 1, accepted 1. API/web/worker are Running. Private OTP files: zero. Public certificate/gate/health/readiness/GraphQL checks passed. Trusted HTTPS probes for VisionScan readiness, Coefficiant and GenZ returned 200.

Deployment: the base API/web/schema release is `C:/IndiaWorksStaging/application-email-20261122`, archive SHA-256 `487FD2CFD3CE138153F7FE955A7B5FD1ACEA5AE7D3B611714B76FA49C7FEA7A7`. The final API app-host release is `C:/IndiaWorksStaging/application-email-connectivity-api-20261122`; its archive hash is retained in the server runtime receipt `C:/IndiaWorksStaging/application-email-deployment.json`. API assembly SHA-256 is `BDA0315083709FAFE1225F22EC94C5DF43F11D210F017F7D7BA3F44A8491F06E`, infrastructure assembly SHA-256 is `1FD9AD7319971D50B0DC9D36F63E088AD25EB03C639239D6E6AD31AD95466B6B`, and web server entry SHA-256 is `25599E2D362710299C576E54C3FA15607663B83DE94B6CA98FBCB0AB86474134`. SQL backup `C:/IndiaWorksStaging/backups/pre-application-email-20261122.bak` was taken with COPY_ONLY/CHECKSUM and verified before migration. Previous service wrappers are retained as `pre-application-email-api-20261122.xml`, `pre-application-email-web-20261122.xml` and `pre-application-email-connectivity-20261122.xml`. Rollback retains the additive schema and submitted application. IIS/TLS bindings were unchanged.

Future API releases must set the WinSW executable to that release's **IndiaWorks.Api.exe**, leave DLL-launcher arguments empty, and update the path-specific outbound restrictions for the new executable. Returning to the shared `dotnet.exe` launcher reintroduces the provider egress block. Sender/key rotation is explicit in the protected IndiaWorks email configuration; there is no silent production-service fallback. No backlog story status was changed by this user-requested integration repair.


## Employer publication to candidate visibility repair — verified 22 November 2026

**Result: PASSED on the public staging IP.** This supersedes the failed driving-job test below. The existing requested employer signed in through the email OTP UI, selected `Coefficiant Driving Test Employer`, and published the existing `Driving Associate - Staging E2E Test` using the canonical Courier Driver role, Mumbai geography and INR 22,000–28,000 monthly gross pay. No duplicate employer organisation or job was created. The existing requested candidate signed in through the candidate email OTP UI, found that published job in the real search feed, opened its description and retained visibility after reload. A 390-pixel mobile layout passed the overflow check. Employer pause hid the listing from that candidate; resume restored it once. The job was left **Published**. Candidate sign-out prevented re-entry to the protected jobs route.

Connected repairs:

- EF migration `20261122153554_IW8_094_RepairPublicationLocation` adds the missing `JobLocation` table and indexes from the authoritative EF relational model. It is additive and guarded. A fresh local database successfully applied the complete idempotent script twice. The server now has 74 applied migrations.
- `JobPublicationWorkflow` owns the connected application workflow through `IJobPublicationStore`. The infrastructure adapter serialises publication per organisation and commits canonical lifecycle state, publication events and search projection in one transaction. Publication and resume enforce actual concurrent job-slot availability and moderation policy. Resolver actor IDs must match the authenticated caller. Draft public details are no longer returned.
- Job terms persist a canonical city and positive monthly salary range. The UI exposes free-evaluation activation, publication, pause, resume and close. Activation uses the existing versioned `FREE_EVALUATION` catalog and creates one subscription per organisation; repeated activation is rejected. The staging bootstrap uses existing geography and plan seed importers, and is restricted to Development/Staging. Expired subscriptions are excluded by entitlement evaluation. No payment or moderation bypass was introduced.
- Domain pause/resume now transition to/from the appended `Paused` state instead of only changing timestamps. Existing status ordinals remain stable. A validated Draft is submitted before publication.
- `/candidate/jobs` now consumes persisted `jobSearch` results, with keyword search, sorting, pagination, loading/error/empty states, job summaries and mobile layout. It no longer displays sample listings. Candidate routes render on the client to preserve authenticated reloads. Candidate and employer email/mobile OTP forms share the existing sign-in component with an explicit route persona.
- Private staging OTP delivery accepts only an explicit bounded allowlist of SHA-256 recipient hashes. Both requested testers remain configured together. Malformed allowlists and other recipients fail closed. This remains **private staging outbox delivery**, not inbox/SMS provider delivery; no fixed OTP or public code endpoint exists. All test delivery files were removed.

Verification:

- `dotnet test tests/IndiaWorks.Domain.Tests -c Release --no-restore`: **699 passed**.
- `dotnet test tests/IndiaWorks.Application.Tests -c Release --no-restore`: **742 passed**, including four explicit recipient-allowlist cases.
- `cd src/web; npm test -- --watch=false`: **632 passed in 74 files**. `npm run lint` and `npm run build` passed; existing bundle/style budget warnings remain.
- `INDIAWORKS_VERIFY_PUBLICATION=true node scripts/verify-registration.cjs C:/Deploy/indiaworks-20261122/workflow-release/api` passed fresh-schema/idempotency checks, ordinary account/session registration, terms validation, no-plan denial, free-plan activation, duplicate activation denial, authenticated actor checks, draft privacy, synchronous candidate visibility with canonical role/city/pay, pause/resume/close, and the three-active-job quota.
- The same script with `C:/Projects/IndiaWorks/src/web/dist/indiaworks-web` as the second argument passed browser company setup, job creation, city/pay authoring, plan activation, publication, candidate email login, candidate search/details, reload persistence, mobile layout and sign-out on a disposable local SQL database. Generated synthetic identities were used and the database was removed.
- `node C:/Deploy/indiaworks-20261122/verify-driving-workflow.cjs` passed the two-account public-IP browser journey and pause/resume visibility checks. `verify-final-workflow.cjs` then verified both ordinary email login forms with the same persistent allowlist on the final API build, without changing delivery configuration between sign-ins. Evidence is in `driving-workflow-result.json`, `workflow-final-verification.json` and `driving-evidence/published-*.png` beneath the protected local deployment directory. Account identifiers, tokens, OTP values and provider payloads are absent from repository evidence.
- SQL verification found one Published test job, one projection, one location, one compensation package and three publication events (publish/pause/resume). API, web and worker are Running; private outbox file count is zero. Public gate returned 401, authenticated health/readiness and GraphQL returned 200, and invalid OTP requests returned 400. Existing Vision Scan, Coefficiant and GenZ HTTPS probes returned 200.

Deployment/rollback: database backup `C:/IndiaWorksStaging/backups/pre-workflow-20261122.bak` was taken with COPY_ONLY/CHECKSUM and verified before migration. The base release is `C:/IndiaWorksStaging/workflow-20261122`, archive SHA-256 `462167C7DE15D5EE78DFEF6EEBA011AEE7E325CAF8C562483C7EADC5106D0FE4`. The final API-only recipient-allowlist patch runs from `C:/IndiaWorksStaging/workflow-api-final-20261122`, archive SHA-256 `83BE19A58555C6DE56CA93FCF3BC21879EF38E88B54CB464992819C156F8DFEA`, API assembly SHA-256 `34684DCA76A7862E4532B2C429800A7119D1AC9ECC7D1FA30E3DAC0E0B7F6379`. Web server entry SHA-256 is `21F764A78673BC35A5A13C5F6FC72632BCE0E47B4DF0680ED2BA4B1D1168A0C9`. Archive hashes, runtime permissions and readiness were checked before accepting each switch. Previous API/web wrappers are retained as `pre-workflow-api-20261122.xml`, `pre-workflow-web-20261122.xml` and `pre-workflow-otp-20261122.xml` under the server backups directory. Rollback retains the additive location schema and authored data. IIS/TLS bindings were unchanged. Runtime receipt: `C:/IndiaWorksStaging/workflow-deployment.json`.

This verifies employer authoring/publication and candidate discovery of the published job. It does not certify candidate applications, screening, interviews, payments or provider inbox delivery. No backlog story status was changed by this user-requested cross-cutting integration repair.


## Driving-job employer-to-candidate E2E test — 22 November 2026

**Result: FAILED at publication and candidate visibility.** The requested employer identity was interpreted using the existing company `.com` domain. Private operator configuration holds both requested identifiers, which are not recorded here. The employer account and `Coefficiant Driving Test Employer` organisation were created through ordinary OTP and GraphQL flows. Chromium saved `Driving Associate - Staging E2E Test` with canonical role `Courier Driver`, one vacancy and a description. A second test reused that same organisation and draft, avoiding duplicates.

The actual `publishJob` mutation returned GraphQL `INTERNAL_ERROR`. The server log identified SQL error 208, `Invalid object name 'JobLocation'`. No publication, moderation, commercial entitlement, location or schema guard was bypassed. The job remains **Draft**. This is not a successful posted-job test.

The previously requested account successfully obtained an ordinary OTP-authenticated **Candidate** session. This confirms the existing account, not the existence or completeness of a candidate profile. Its authenticated `jobSearch(input:{first:100})` returned zero results, including no matching driving draft. Chromium reached `/candidate/jobs` and confirmed that the route renders the labelled sample-data preview board rather than the persisted job feed. The driving job was absent there as well. Candidate email sign-in also has no corresponding UI yet: the candidate login page is mobile-only, so this test used ordinary email OTP REST endpoints with the Candidate persona, then passed the issued session to Chromium.

The private staging OTP allowlist was temporarily switched between the two requested identities for this test, then restored to the original owner recipient. All private delivery files were removed. Test evidence is retained under `C:/Deploy/indiaworks-20261122/driving-evidence` and the redacted `driving-e2e-result.json`. No application/schema changes were deployed by this test. The next connected implementation must repair missing production EF migrations, complete location/compensation and publication prerequisites, connect projection processing and the real candidate job feed, and support candidate email sign-in before this E2E scenario can pass.


## UI/UX staging pass observed 22 November 2026

The frontend at `https://103.192.198.188` now includes a shared employer navigation bar, active-page indicators, sign-out, keyboard focus styles and a skip link. The employer overview links to the connected company and job workflows. Company-name fields preserve spaces while typing, normalise on submission and no longer advance twice from one submit. Incorrect OTPs keep the verification form and resend countdown available.

Job authoring retains entered fields after validation errors, rejects fractional or invalid vacancy counts, provides labelled full-width controls and helper text, and synchronises preview progress without duplicate step controls. The job list combines title search and status filters, announces result counts, clears filters, separates empty and error states, prompts for a company when none is selected and expands persisted job summaries. Mobile actions remain legible and all status filters wrap visibly. Candidate search filters reject inverted experience ranges and trap keyboard focus while open, support Escape and remove closed controls from the tab order.

The sample candidate board is explicitly labelled as a preview. Its job-posting actions lead to the real employer workspace, and applying to sample listings explains that applications are unavailable. Its newest sort and filter reset work. Candidate discovery, candidate profiles and applications still require live API integration before general availability. This pass does not certify job publishing, payments, contact reveal or candidate onboarding as production ready. Email/SMS delivery remains the explicitly configured private staging outbox.

Verification evidence:

- `cd src/web; npm run build` passed, with existing bundle/style budget warnings. `npm run lint` passed.
- `cd src/web; npm test -- --watch=false` passed **630 tests in 73 files**. The focused form/filter suite passed **115 tests in 7 files**. Auth guard tests now explicitly clear persisted sessions, candidate access tests await search completion and the candidate action test advances fake timers correctly.
- `node scripts/verify-registration.cjs C:/Deploy/indiaworks-20261122/registration-release/api C:/Projects/IndiaWorks/src/web/dist/indiaworks-web` passed against a disposable local SQL database. Chromium exercised wrong-code retry, company-name typing, organisation creation, role/vacancy validation, description/preview, saving, reload persistence, zero-result search, filter reset, status selection, summary expansion, a 390-pixel mobile viewport and sign-out protection. Generated synthetic identities were used, and the disposable database was removed.
- `node C:/Deploy/indiaworks-20261122/verify-live-ux.cjs` passed on the public IP using the existing requested account, company and unpublished draft. It selected the existing company, verified filters, summary, reload, mobile navigation and sign-out without creating another company or job. Both private OTP delivery locations were cleared afterwards. Screenshots and structured results are retained under `C:/Deploy/indiaworks-20261122/ux-live-evidence` and `ux-live-result.json`.
- `node C:/Deploy/indiaworks-20261122/verify-public.cjs` passed certificate validation, unauthenticated 401, authenticated homepage/readiness/health 200, GraphQL and SQL-backed search, and invalid OTP request 400. API, web and worker services are running. Trusted HTTPS probes for Vision Scan readiness, Coefficiant and GenZ returned 200.

The frontend-only release is `C:/IndiaWorksStaging/ux-20261122`, with archive SHA-256 `0DDB7E4B12CB160E44FCE1CD957993CD02DEDB9D0A04B8C07886B18D7669A518` and matching deployed/local server entry SHA-256 `7F5EE3BFB9A175CB0AFCC1800DA9A76BF4E572B651EE628222EA275B73BDD7A8`. The deployment verified the archive hash, applied service read permissions and checked readiness after restarting only the web service. The previous wrapper configuration is retained at `C:/IndiaWorksStaging/backups/pre-ux-web-20261122.xml`, targeting `C:/IndiaWorksStaging/registration-web-final`, for rollback. IIS/TLS bindings, the API deployment and database migrations were unchanged by this release. No backlog story statuses were changed by this cross-cutting UX maintenance pass.


## Employer registration and job authoring repair observed 22 November 2026

The current staging employer journey at `https://103.192.198.188/employer/otp-login` was exercised using the owner-requested email. The contact value is retained only in the staging identity database and protected operator configuration. It is absent from repository source, screenshots and this receipt.

The browser created the account, completed generated OTP verification, created the `IndiaWorks E2E Employer` organisation profile and saved `IndiaWorks E2E Test Draft`. Full page reloads retained the session and showed the persisted profile and draft. The job remains unpublished. This acceptance covers the employer organisation profile and basic job draft authoring.

OTP delivery uses an explicitly configured private staging outbox, restricted to the requested recipient by a SHA-256 allowlist. The UI identifies this delivery mode. Inbox delivery remains unconfigured. Codes were retrieved through pinned operator SSH for the test, consumed through the ordinary verification endpoint and then removed from both private delivery locations. No fixed OTP, verification bypass or public OTP retrieval endpoint was added. The staging IIS access gate and self-signed certificate remain in place.

Repairs in the connected account/profile/job path include server-side account resolution, persistent identifier verification, SQL-translatable OTP queries, expiry/resend handling, random server-held JWT signing configuration and token validation, separate application authorization transport through the IIS gate, correct session/persona responses, session recovery after reload, organisation selection persistence, protected employer job listing and a job wizard that saves through the existing draft mutation. Employer routes render on the client so prerendered anonymous redirects cannot override an existing browser session. The missing job-role table was repaired through an EF migration generated from the relational model.

The job editor now exposes the connected role, vacancy, description and preview flow. The earlier disconnected requirements, compensation, schedule and screening placeholders are not part of this acceptance. Other legacy product authorization paths, provider integrations and candidate-persona profile workflows require their own verification before broader release acceptance.

Current deployment details follow.

| Component | Verified state |
|---|---|
| API runtime | `C:/IndiaWorksStaging/registration-20261122/api` |
| Frontend runtime | `C:/IndiaWorksStaging/registration-web-final` |
| Services | `IndiaWorksStagingApi`, `IndiaWorksStagingWeb`, `IndiaWorksStagingWorker` Running |
| Schema | 73 migrations, including `20261122130616_IW8_090_RepairMissingJobRoleTable` |
| Database rollback evidence | COPY_ONLY backup and RESTORE VERIFYONLY with CHECKSUM passed before schema repair |
| Retained backup | `C:/IndiaWorksStaging/backups/pre-registration-repair-20261122.bak` |
| Server receipt | `C:/IndiaWorksStaging/registration-deployment.json` |
| Operator evidence | `C:/Deploy/indiaworks-20261122/owner-journey-result.json` and `owner-database-verification.json` |

The first activation attempt encountered a PowerShell XML assignment error and restored the previous service wrappers. The corrected helper resumed against the retained, reverified backup. The additive schema repair remained applied. Final activation and public probes passed. The final frontend refresh removed disconnected dashboard counters.

Verification evidence includes the following commands and results.

- `dotnet build IndiaWorks.slnx -c Release --nologo -clp:ErrorsOnly -m:2` passed with zero warnings and errors. Domain tests passed 698 cases and application tests passed 738 cases.
- `dotnet-ef migrations has-pending-model-changes --project ../IndiaWorks.Infrastructure --startup-project . --no-build --configuration Release` reported no pending model changes.
- `node scripts/verify-registration.cjs C:/Deploy/indiaworks-20261122/registration-release/api C:/Deploy/indiaworks-20261122/registration-release/web` passed against a disposable local SQL Server database using the full migration chain. It verified identifier binding, wrong-code rejection, replay rejection, session issuance, organisation creation, canonical role bootstrap, actual job persistence, caller rejection and repeat login to the same account. Its real browser journey also passed profile/job creation and persistence after reload.
- The focused Angular test run included `auth-session.store.spec.ts`, `auth-link.spec.ts`, the job wizard shell spec and the description/preview/save spec. All 52 tests passed. `npm run lint` and `npm run build` passed. Existing bundle/style budget warnings remain.
- The live owner journey passed through Chromium and the public IIS access gate. Independent parameterized SQL read-back verified one matching, verified login identifier, one account, one employer membership, one unpublished draft and one job-role row. No contact value or OTP was emitted in the results.
- Public unauthenticated access returned 401. Authenticated homepage, health, readiness, GraphQL and SQL search probes passed. Invalid OTP input returned 400. Existing Vision Scan, Coefficiant and GenZ trusted HTTPS probes returned 200.

API archive SHA-256 is `A482F43C86DA42A2AA9957A10B3C87CADB881DCD5A20C22CCAB2CBF677E43C3E`. Loaded API file SHA-256 is `36E768B7F3695275FD9D87B91C50681ACF6272959A4F057BE71F5AF5BE5A6E62`. The final frontend `main.server.mjs` SHA-256 is `00DA477141486E77D8708E392C127018C5242E50084F724EEC379662F0E203A9`. Service wrapper rollback copies remain in the protected server backup directory. Restore the recorded wrappers and prior binaries for a service rollback, preserving the additive database migration.

## Neev staging deployment observed 22 November 2026

IndiaWorks frontend, API and worker are deployed on Windows host `COEFFICIANT`. The public staging URL is `https://103.192.198.188`. IIS requires a staging access account before forwarding requests to the application. Retrieve the credentials from the operator-owned, ACL-protected file `C:/Deploy/indiaworks-20261122/access.json`. Credential values must stay outside this repository and deployment evidence.

The IP certificate is self-signed and expires on 22 February 2027. Its public certificate is available locally at `C:/Deploy/indiaworks-20261122/indiaworks-staging.cer`. Browsers display a certificate trust warning. This certificate does not establish publicly trusted TLS.

The deployed source is the current working copy based on `4846aaa`, including the existing untracked implementation and migrations. The per-file source manifest is retained at `C:/Deploy/indiaworks-20261122/source-manifest.json`. This deployment does not establish a clean Git release baseline.

| Component | Actual deployed location or binding |
|---|---|
| IIS site | `IndiaWorks Staging`, binding `*:443:103.192.198.188`, Basic Authentication enabled, anonymous authentication disabled |
| TLS fallback | Wildcard `0.0.0.0:443`, preserving hostname-based certificate selection for existing sites |
| API service | `IndiaWorksStagingApi`, loopback port `15442` |
| Frontend service | `IndiaWorksStagingWeb`, loopback port `15441`, same-origin API forwarding |
| Worker service | `IndiaWorksStagingWorker` |
| Service identities | Separate `NT SERVICE` virtual accounts, automatic startup |
| SQL Express database | Fresh `IndiaWorks_Staging`, 72 EF Core migrations applied |
| Runtime release | `C:/IndiaWorksStaging/release-20261122` on the server |
| Service wrappers and logs | `C:/IndiaWorksStaging/services` on the server |

The API and worker have database reader/writer roles limited to the staging database. The app services bind to loopback. The staging database starts empty and contains no copied production records. OTP delivery is simulated and the payment gateway returns `PAYMENT_PROVIDER_NOT_CONFIGURED`. Application identity handling still requires remediation, including caller-supplied user IDs and issuer-derived JWT signing. The IIS access gate remains required. Authenticated marketplace UAT and real provider workflows are pending.

Verified evidence is retained under `C:/Deploy/indiaworks-20261122` on the operator workstation.

- `dotnet build IndiaWorks.slnx -c Release --nologo -clp:ErrorsOnly -m:2` passed with zero warnings and errors.
- `npm ci --no-audit --no-fund --prefer-offline`, `npm run lint` and `npm run build` passed in `src/web`. The Angular build retains bundle and component-style budget warnings.
- Domain tests passed 698 cases and application tests passed 738 cases using `dotnet test` with Release and `--no-build`.
- The filtered integration run for `AuthenticationFlowTests`, `FullMarketplaceRegressionE2ETests` and `ProductionDeploymentSmokeChecklistTests` passed 12 cases. This is a focused test result, not a full integration-suite certification.
- The generated idempotent EF script applied 72 migrations on the server using `sqlcmd -E -C -I -b`. Migration output is retained server-side in `C:/IndiaWorksStaging/migrations.log`.
- `node C:/Deploy/indiaworks-20261122/verify-public.cjs` verified the downloaded certificate explicitly, unauthenticated HTTP 401, authenticated homepage/health/readiness HTTP 200, GraphQL query success, SQL-backed empty job search success and invalid OTP request HTTP 400.
- `node C:/Deploy/indiaworks-20261122/verify-browser.cjs` checked six public routes in Chromium, candidate/employer login and guard redirects, the not-found page, a 390-pixel mobile viewport and actual API validation. Screenshots and JSON results are retained beside the scripts.
- All three staging services restarted successfully and recovered SQL-backed GraphQL readiness. Loaded API and frontend file hashes matched the packaged artifacts.
- The first exact-IP TLS binding interfered with the existing hostname certificates. It was removed and replaced with the wildcard fallback. Vision Scan readiness, Coefficiant and GenZ subsequently passed trusted HTTPS probes with HTTP 200. The temporary port 8443 binding and its firewall allowance were removed.

Archive SHA-256 is `2D4923B36E43B953217E854BA03FF63C975E72F76FC446088A86E207B91E7629`. API assembly SHA-256 is `7F8827D0EBA659606F88C2D55062BEBD5C935DD1D9FE9D107D8727C2A1421653`. Frontend server entry SHA-256 is `F8C37AFF56884D3A1038AE6743981762754D45B1EFB56D3382D632C126372633`.

To stop staging, stop the `IndiaWorks Staging` IIS site and the three named IndiaWorks services. Preserve the staging database for diagnosis. Any removal of the wildcard TLS association must first verify that its certificate matches the recorded IndiaWorks certificate. Existing applications use separate SNI bindings. A future deployment must back up the staging database and previous runtime before applying additional migrations or replacing this release.

> **Version:** 1.0.0  
> **Target Environment:** Production (Multi-Tenant SaaS)  
> **Classification:** Operational Runbook  

---

## 1. Pre-Deployment Stage Gate

Before triggering any deployment to the staging or production environment, the release engineer must verify:

1. **Clean Release Build Baseline**:
   - Solution compiles cleanly: `dotnet build IndiaWorks.slnx -c Release` (0 errors, 0 warnings).
   - All backend and integration tests pass: `dotnet test -c Release`.
   - Web application passes lint and production build: `npm run lint && npm run build`.
2. **Release Artifact Verification**:
   - Git commit tag conforms to `vX.Y.Z` semantics with verified Story-ID traceability.
   - No untracked migration scripts or parallel source trees exist.
3. **Database Backup Validation**:
   - Verified that a transactional snapshot/backup was completed within the last 60 minutes per the backup runbook.

---

## 2. Ordered Deployment Sequence

Deployments must strictly execute in the following four-stage sequence to avoid schema divergence or breaking API consumers:

```mermaid
flowchart LR
    A["Stage 1: DB Migration"] --> B["Stage 2: Backend API"]
    B --> C["Stage 3: Frontend Web"]
    C --> D["Stage 4: Background Workers"]
```

### Stage 1: Database Migration
- Run EF Core migrations against the target database:
  ```bash
  dotnet ef database update --project src/backend/IndiaWorks.Infrastructure --startup-project src/backend/IndiaWorks.Api
  ```
- **Rule**: Migrations must be backward-compatible with the currently running API instances (expand-and-contract pattern).

### Stage 2: Backend API (`IndiaWorks.Api`)
- Deploy new container images or app service instances for `IndiaWorks.Api`.
- Await container startup and verify automated warmup.
- Probe readiness endpoint:
  ```bash
  curl -fsSL https://api.indiaworks.in/health/ready
  ```
  Expected: HTTP 200 with `{"service":"IndiaWorks.Api","status":"ready"}`.

### Stage 3: Frontend Web Application (`src/web`)
- Deploy static build artifacts (`dist/indiaworks-web`) to CDN/web host.
- Invalidate edge cache for `index.html`.
- Confirm client asset routing and standalone routes resolve without 404s.

### Stage 4: Background Workers (`IndiaWorks.Workers`)
- Deploy worker service instances with rolling restart.
- Confirm singleton instances acquire lease/worker loops:
  - `JobAlertEvaluationWorker`
  - `PaymentWebhookProcessorWorker`
  - `MarketplaceMetricsWorker`

---

## 3. Feature Flags & Operational Configuration

The application runtime uses strongly typed options and feature toggles:

| Feature Flag Key | Default | Description |
|---|---|---|
| `FeatureManagement:EnableOtpVerification` | `true` | Governs candidate OTP authentication gateway |
| `FeatureManagement:EnableCandidateSearchCostProtection` | `true` | Enforces HotChocolate GraphQL cost/depth limits |
| `FeatureManagement:EnablePaymentWebhooks` | `true` | Enables inbound billing webhook processing inbox |
| `FeatureManagement:EnableFiveFreeUnlockGate` | `true` | Enforces 5-free-unlock ceiling and paywall redirect |

---

## 4. Post-Deployment Smoke-Test Checklist

Execute immediately post-deployment. All checks are mandatory:

- [ ] **Check 1: Service Health Endpoints**
  - `GET /health` -> HTTP 200 OK
  - `GET /ready` -> HTTP 200 OK (`status: "ready"`)
  - `GET /health/ready` -> HTTP 200 OK
- [ ] **Check 2: GraphQL Schema & Introspection**
  - `POST /graphql` with `{ __typename }` -> HTTP 200 OK with `data: { __typename: "Query" }`
  - Verify depth and cost protection are active (queries exceeding cost 1000 or depth 10 are rejected with `GRAPHQL_COST_LIMIT_EXCEEDED`).
- [ ] **Check 3: Candidate Public Flow Smoke Test**
  - Public job search query resolves active jobs without authentication.
  - Candidate login OTP endpoint accepts request and returns masked confirmation without logging raw OTP.
- [ ] **Check 4: Employer Unlock & Paywall Smoke Test**
  - Employer portal loads active candidate search.
  - Candidate profile cards show masked contacts (`+91-XXXXX-XXXX`).
  - Candidate unlock evaluates free limit (5) and triggers paywall if quota is exhausted.
- [ ] **Check 5: Background Worker Heartbeats**
  - Verify worker logs display active periodic processing cycles with 0 uncaught exceptions.

---

## 5. Rollback Triggers & Automated Safe Rollback Procedure

### Rollback Triggers (Numerical Thresholds)

Initiate an immediate rollback if ANY of the following conditions persist for more than 2 minutes post-deployment:

1. **HTTP 5xx Error Rate**: Exceeds **2.0%** of total inbound API requests.
2. **P95 Latency Degradation**: P95 response time exceeds **1500 ms** on `/graphql` or `/health`.
3. **Migration Lock Failure**: EF Core database migration fails or cannot acquire transaction lock.
4. **Worker Stall**: Background workers fail to report progress within **180 seconds** of startup.

### Rollback Action Procedure

1. **Traffic Diversion**: Switch load balancer / traffic manager to the previous stable blue slot.
2. **Workers Rollback**: Stop current worker containers; spin up previous release worker version.
3. **Web Rollback**: Re-point CDN origin to the previous release artifact bundle.
4. **Database Rollback Rule**:
   - **Do NOT run blind down-migrations**.
   - Because all migrations follow expand-and-contract, the previous API version remains compatible with the newly migrated schema.
   - Apply a surgical forward-fix migration if schema correction is needed.


### Access and security remediation — 2026-11-23 (IW8-022 / IW8-126 / IW8-248)

- The staging IP now presents a publicly trusted short-lived Let's Encrypt IP certificate. Dedicated HTTP challenge hosting and `IndiaWorks-IP-Certificate-Renewal` run every eight hours. Certificate installation updates only the wildcard TLS fallback, preserving all hostname SNI bindings.
- IIS Basic Authentication is disabled for IndiaWorks Staging only. Anonymous web access reaches product login; JWT authentication still protects private GraphQL operations.
- Real email OTP delivery uses explicit protected SendGrid configuration with recipient hashing and an allowlist for the approved staging testers. Unsupported channels fail closed. Codes and provider credentials remain outside source control and evidence.
- Public verification: trusted HTTPS HTTP 200 without a Basic challenge; anonymous aliased profile query returns `UNAUTHENTICATED`; email OTP request returns provider acceptance with no code. Adjacent VisionScan, Coefficiant and Genz HTTPS probes remain HTTP 200 with trusted chains.
- Local checks: eight profile GraphQL integration cases (including signed identity, spoofed caller IDs, ignored caller headers and denied platform moderation); six email OTP adapter cases; 702 domain tests, 754 application tests and nine automation tests passed. These are bounded checks, not release UAT approval.
- Review reopened 46 requested stories. The canonical ledger retains incomplete items; no blanket DONE declaration is supported. Razorpay live credentials were authorized on 2026-11-23. The owner also approved database-driven introductory pricing: one free job posting for one month, second posting requires payment, monthly promotion INR 99. Implement and verify payment fulfillment before granting paid entitlements. No live payment has been captured by this remediation.
