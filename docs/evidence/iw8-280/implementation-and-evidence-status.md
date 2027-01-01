# IW8-280 release rehearsal and sign-off evidence

IW8-280 remains **in progress**. Use the [release decision checklist](../../runbooks/FINAL_RELEASE_GO_NO_GO_CHECKLIST.md) for the production decision and the [deployment smoke checklist](../../runbooks/PRODUCTION_DEPLOYMENT_SMOKE_TEST_CHECKLIST.md) for target and rollback receipts.

## Source and diagnostic verification

- [Draft PR #47](https://github.com/dwivediSaransh/werkindia/pull/47), head `ffcfb103ddbeb2dc6d3c61a0caa2e1a41bbdf04c`, introduced the bounded search load harness. The [original hosted checks](https://github.com/dwivediSaransh/werkindia/actions/runs/53158956493) passed on that head.
- Protected `main` at `1d1463c104716e00e5f37f506f9c8fb9d805fe4c` includes the Windows runtime preflight. [Canonical run 53167800264](https://github.com/dwivediSaransh/werkindia/actions/runs/53167800264) passed technical verification, including Docker rehearsal. Release qualification failed and the production bundle was skipped.
- The [earlier Docker diagnostic](https://github.com/dwivediSaransh/werkindia/actions/runs/53132393648) for `dd888e04e5ea08d9c97b0ae602259e881c6b73d2` recorded 79 migrations on the fresh database, unchanged history after a second apply, 78 restored migrations from the preceding schema, a checksum-verified backup, preserved synthetic data, and packaged service smoke. Use each run only as evidence for its own source.
- Run `./load-tests/test-search-load-test.ps1` to exercise the real harness on loopback. The positive fixture returns twelve complete searches. The negative cases reject HTTP redirects, GraphQL errors returned with HTTP 200, HTTP 200 with null data, and unapproved targets. The Windows backend job runs this test. The load harness records measured request latency and wall-clock throughput for an isolated environment.

## Evidence to attach before GO

Record each receipt against the final immutable protected `main` SHA and the Neev Windows target for `jobleu.com`. Preserve prior observations with their original target, SHA and UTC date, and document whether they apply to the final build. Use redacted receipt IDs in the approval and keep supporting detail in the approved private location.

| Role in the signed approval | Receipt needed |
| --- | --- |
| `Product` | Approve the Malad, Mumbai driver and domestic-helper launch scope for candidates and employers. Record approved prices, free unlock and paid entitlement behavior, support readiness, and explicit launch exclusions. |
| `Technical` | Record the exact protected-main technical run, reviewed migration plan and separate SQL approval, backup verification and timed isolated restore, and named API/web/worker rollback steps. Record Neev's x64 .NET and ASP.NET Core compatibility with the framework-dependent bundle, IIS SNI/TLS and renewal, maintenance response, and same-origin readiness. After qualification publishes the artifact, bind its producer run and digest to the activation and rollback receipts. |
| `SecurityPrivacy` | Record tenant and Admin authorization, candidate consent and privacy checks, Firebase project/domain and India SMS configuration, provider webhook authentication and replay handling, and redaction verification. |
| `QA` | Attach exact-build regression and pilot results, including latency, SQL query counts and worker backlog drain against agreed thresholds. Attach the Candidate and Employer HTTPS SMS sign-in and session outcomes and the Razorpay quote, capture, authenticated delivery and exact-once entitlement outcomes. Record UTC dates and redacted receipt IDs. Attach the triage record with a severity and disposition for each finding and retests that establish zero open Sev1 and Sev2 defects. |

The owner reported Firebase OTP and Razorpay verification on the live site. The exact-build redacted receipts are still needed for release acceptance. The existing self-contained deployment bundles .NET 11, and the standard Neev shared runtimes observed were .NET 10. Record the runtime-only preflight from the intended launcher once the target is approved for the framework-dependent artifact.

Once the four authorized approvers have recorded their receipts, the release authority signs the approval for repository `dwivediSaransh/werkindia`, the full final `sourceSha`, target `jobleu.com`, decision `GO`, numeric `openSev1: 0` and `openSev2: 0`, and a future UTC `expiresAtUtc` in `yyyy-MM-ddTHH:mm:ssZ` form. Each `signOffs` entry includes its exact role and receipt ID. A new source SHA or expired approval requires renewed approval. Exclude names, phone numbers, OTPs, credentials, payment details and raw provider payloads from the checked-in record.
