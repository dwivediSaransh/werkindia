# Deployment and Rollback Operations Guide

## 1. Scope and Architecture Alignment

This guide documents operational practices for deploying the IndiaWorks modular monolith (.NET 11, HotChocolate GraphQL, EF Core, Angular standalone web).

## Jobleu production target and source qualification

The owner-selected public brand/domain is `jobleu.com`. Preserve the IndiaWorks repository, modular monolith, EF migration history and stable `IW8-*` story IDs. The owner manages DNS in Spaceship and wants the backend, frontend and database release completed before DNS cutover. Both candidate recruitment and client enquiries are intended; recruitment locations and the supported client-enquiry journey still need confirmation.

**Production activation requires a protected canonical `main`, successful checks on its exact immutable SHA, and an approved release gate.** A merged PR alone does not establish branch protection or a successful producer run. Never deploy a dirty checkout, feature branch, or unmerged preparation PR. Do not enable new CI pipelines outside the owner's existing pilot scope.

For each producer run retain repository URL, canonical branch, SHA, source-archive digest, SDK and dependency lock inputs, command exit codes, test reports, migration-script digest, API/web/worker archive digest and target qualification. Re-query the remote canonical branch before activation. A newer pending/failed producer must block activation rather than selecting an older successful artifact. Store environment-specific credentials separately; retain backup verification and previous service/configuration references in an ACL-protected operator receipt. A failed or incomplete run must explicitly record `ProductionQualified: false`.

### Canonical build and handoff

The [verification workflow](../../.github/workflows/jobleu-verification.yml) requires backend build and technical tests, frontend tests, browser regression, dependency audit, backlog validation and a Docker release rehearsal on pull requests and pushes to `main`. The existing required GitHub check remains **Jobleu release verification**. The two release decision and critical-defect assertions run in **Qualify canonical Jobleu release** after those checks succeed on a protected push to `main`.

The Docker rehearsal builds a temporary package with the SDK pinned in `global.json`. It deploys the package to a private Docker network without published ports or provider credentials. SQL Server applies the packaged script twice to an empty database. A second database starts at the preceding EF migration, takes a checksum-verified backup, upgrades and restores that backup side by side. The rehearsal compares both migration histories and checks that a synthetic marker survives. It starts the API, Angular SSR and worker from the extracted ZIP, then probes SQL-backed readiness, rendered HTML, a browser asset, public GraphQL and anonymous employer access through the same ingress. Candidate and employer sign-in use the private staging OTP adapter with reserved test addresses. The employer saves and reads a job draft, and the candidate is denied access to that organisation's drafts.

The release authority configures the `jobleu-release-qualification` environment with the trusted RSA public key in `JOBLEU_APPROVAL_PUBLIC_KEY` and keeps the signing key outside GitHub Actions. `JOBLEU_APPROVAL_DOCUMENT` and `JOBLEU_APPROVAL_SIGNATURE` hold the Base64-encoded, exact JSON bytes and detached RSA-PSS SHA-256 signature as environment secrets. The signed document records `repository`, `sourceSha`, `target`, a `GO` decision, numeric zero values for `openSev1` and `openSev2`, `expiresAtUtc` in UTC, and `signOffs` with a `role` and `receiptId` for each of Product, Technical, SecurityPrivacy and QA. The release authority reviews the provider, scope and defect evidence before signing. Keep approver identities and supporting records in the approved private location.

Only qualified protected-main runs can publish a bundle. The artifact name includes the SHA and run attempt. It contains `jobleu.zip` with the API, worker, Angular browser and SSR bundle, and idempotent EF SQL script. The producer repeats the Docker rehearsal on that exact archive, then attests its digest before upload. The accompanying `provenance.json` records the archive, SQL, source archive and web lockfile SHA-256 digests. The `migration-rehearsal.json` receipt records the baseline, backup and restore results and the packaged runtime smoke result.

Before qualifying Neev, verify the GitHub artifact and the ZIP and SQL digests against the latest successful producer for the current protected `main` SHA. Verify the ZIP attestation from `dwivediSaransh/werkindia` and require the matching source commit, `refs/heads/main`, and `.github/workflows/jobleu-verification.yml` signer workflow. Use the [production smoke checklist](../runbooks/PRODUCTION_DEPLOYMENT_SMOKE_TEST_CHECKLIST.md) to qualify the target and record separate migration approval, activation and rollback receipts. [GitHub attestation verification](https://docs.github.com/en/actions/how-tos/secure-your-work/use-artifact-attestations/use-artifact-attestations)

Production activation uses the enrolled Neev release path. It requires the server-owned Jobleu application profile, private host identity, protected production environment, an approved SQL migration plan, a verified pre-deployment backup, and rollback configuration for IIS and all three services. The Docker receipt supplies source and recovery evidence for that review. Target receipts must use the actual Windows runtime and the planned production database.

For a framework-dependent bundle, run `./scripts/Invoke-JobleuMigrationRehearsal.ps1 -OutputDirectory <producer-output> -WindowsRuntimeOnly -DotNetExecutable <service-dotnet.exe>` on Neev before approving the migration or activation. Point the command at the producer layout containing `release/jobleu.zip` and `release/provenance.json`. Use the actual Windows x64 .NET launcher selected for both services, with their runtime roll-forward settings. The command verifies the ZIP digest, reads the API and worker framework requirements, and returns the installed compatible versions bound to that digest. It does not touch SQL or start services. If the host lacks a required framework, stop the release and provision and requalify the approved runtime before proceeding. Windows LocalDB rehearsals run the same check before SQL.

When rehearsing `migrate.sql` with Windows ODBC `sqlcmd`, use `-b -I` to abort on SQL errors and enable quoted identifiers for filtered indexes. Apply the same file twice to a disposable database and compare `dbo.__EFMigrationsHistory` after each pass. [SQL Server sqlcmd options](https://learn.microsoft.com/en-us/sql/tools/sqlcmd/sqlcmd-utility?view=sql-server-ver17#query-execution-options)

### Domain routing contract

- `https://jobleu.com`: Angular frontend. Keep the browser's existing same-origin `/graphql` transport and `/api/` OTP/session routes; IIS forwards them to the .NET API. Health/readiness paths also reach the API. Angular routes and static assets reach the web renderer. The existing application does not require a new frontend framework or a second backend.
- Set `NG_ALLOWED_HOSTS=jobleu.com` in the Angular renderer's protected service configuration and preserve the approved apex Host header when IIS forwards web requests. Use a separate explicit loopback allowlist during local rehearsal. Verify the apex redirects to candidate jobs and a prerendered route contains rendered HTML. Angular can return an HTTP 200 client shell for an unapproved host, so a status code alone is insufficient. [Angular allowed hosts](https://angular.dev/best-practices/security#configuring-allowed-hosts)
- `https://www.jobleu.com`: redirect to the apex over trusted HTTPS, preserving path/query. Include both hostnames in the certificate and renewal configuration.
- `https://api.jobleu.com`: optional API hostname if configured; it must forward API routes only, keep authorization intact and never expose SQL Server. A separate API hostname is not required for the Angular frontend's same-origin deployment.
- Use [jobleu-domain.example.json](jobleu-domain.example.json) as a **non-secret merge example**, not a complete runtime configuration or an automatically loaded settings file. Apply its host/origin/base-URL keys deliberately to the intended service's protected configuration after qualification. The existing `Program.cs` explicitly loads its configured protected JSON file; values there can override standard appsettings/environment inputs. Confirm effective values rather than assuming the example was loaded.
- Preserve the existing OTP, employer-email, Admin allowlist and payment-provider settings until their production configuration and approvals are verified. Never copy a staging email allowlist into public onboarding without recognizing that it will reject new applicants. Never disable that allowlist in staging. SMS/WhatsApp OTP is not implemented by the SendGrid email adapter. The owner selected Firebase for mobile OTP; follow [FIREBASE_PHONE_AUTH_SETUP.md](FIREBASE_PHONE_AUTH_SETUP.md) for project/runtime configuration and qualification. Firebase is disabled until that qualification and canonical release gates pass.

### Spaceship changes after server qualification

The observed intended Windows server public address is `103.192.198.188`; recheck ownership/address before cutover. Proposed records are apex A to the approved server, `www` CNAME to `jobleu.com`, and an `api` A record only if the optional API hostname is provisioned. Preserve unrelated MX/TXT records, remove conflicting parking A/AAAA records only as part of the approved cutover, and do not add AAAA without a working IPv6 target. Do not claim the domain is live until authoritative DNS and trusted TLS verify.

First verify frontend, GraphQL, authorization, candidate registration/application and employer review against the qualified target. Then perform DNS/TLS cutover and repeat the same tests on the real hostname. Provider callback/base URLs and sender verification must use the approved domain; changing DNS alone does not repair login, email or payment contracts. The complete release decision remains in `docs/runbooks/FINAL_RELEASE_GO_NO_GO_CHECKLIST.md`.

### 2. Deployment Order Authority
1. Database schema migrations (EF Core code-first).
2. Backend API service (`IndiaWorks.Api`).
3. Frontend web assets (`src/web`).
4. Background asynchronous workers (`IndiaWorks.Workers`).

### 3. Secret Management Principles
- Strictly zero credentials, passwords, or connection strings checked into source control.
- Configuration injected via Azure Key Vault, AWS Secrets Manager, or strongly typed environment variables.
- Application logs must never write raw OTPs, JWT tokens, Aadhaar, PAN, or unmasked candidate contact details.

### 4. Zero-Downtime Deployment
- All database migrations must be non-destructive and backward-compatible.
- Blue/green or rolling restart slot swaps are required for API and Worker containers.
- Rollback triggers (HTTP 5xx > 2%, P95 latency > 1500ms) mandate immediate fallback to the previous slot.
