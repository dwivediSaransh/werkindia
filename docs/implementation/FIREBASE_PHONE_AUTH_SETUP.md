# Jobleu Firebase mobile OTP setup (IW8-028 / IW8-033)

Status: implementation prepared; Firebase Console project-name form is prepared and awaits owner review/acceptance of Firebase Terms; live Firebase project, credentials, domain and delivery qualification are pending. No provider or production deployment has been activated. The existing release NO GO remains in force.

## Authentication contract

The browser obtains explicit consent, runs Firebase reCAPTCHA, requests the SMS, confirms the code and retrieves a fresh Firebase ID token. It posts only that token and Candidate/Employer persona to `/api/auth/otp/firebase/exchange`. Firebase browser state uses memory-only persistence and is signed out after exchange.

The backend uses Firebase Admin SDK to validate signature, project issuer/audience, expiry and revocation. It requires phone-provider authentication within five minutes, an Indian mobile number, and a matching current Firebase user phone. Non-production has an explicit recipient-hash allowlist. Only the verified phone determines the existing Phone LoginIdentifier/UserAccount; caller-supplied account IDs/phone numbers/custom Admin claims are never authority. The normal Jobleu session, refresh rotation, personas and tenant authorization remain authoritative. Firebase tokens cannot directly authorize product GraphQL calls. Admin continues to require the existing email/fresh-session flow.

No EF model change is required: the existing UserAccount, LoginIdentifier, UserDevice and UserSession tables own application identity/session state. A Firebase UID is not a Jobleu account ID. Existing email accounts are not automatically merged with a phone account; account linking requires a separately verified workflow.

## 1. Create/configure the Firebase project

Connect the official Firebase plugin if you want assistance with project configuration, or use [Firebase Console](https://console.firebase.google.com/).

1. Create a Jobleu project and register a **Web app**. Google Analytics is optional for this authentication integration. Use a separate non-production project for testing.
2. In Authentication, enable the **Phone** sign-in provider. Set the SMS region policy to **India only**; new projects may initially permit no regions.
3. Link the required Cloud Billing account yourself after reviewing pricing. Google currently lists the first ten SMS/day as unbilled and India at USD 0.07/message beyond the allowance. Alert-only billing budgets do not cap spending; review available quota/spend controls and their service eligibility separately. Do not enable paid billing through an unattended release command.
4. Add the actual HTTPS app hostnames to Authorized domains: `jobleu.com`, `www.jobleu.com`, and the separately approved staging hostname when used. DNS/HTTPS must actually route that hostname to the qualified app. Do not assume localhost or an IP address will support real phone authentication.
5. For development, configure Firebase fictional test phone numbers/codes in the **non-production project only**. These send no real SMS. Do not register real applicants' numbers as fictional numbers or enable testing bypasses in the shipped browser/backend. The application host rejects Firebase Auth emulator configuration.

Official guidance: [Web phone authentication](https://firebase.google.com/docs/auth/web/phone-auth), [billing requirement](https://firebase.google.com/docs/auth/faq-and-troubleshooting), [pricing](https://cloud.google.com/identity-platform/pricing), [alert-only budgets](https://docs.cloud.google.com/billing/docs/how-to/budgets).

## 2. Configure the server privately

1. Create an operator-managed Google service account in the same project, with the minimum authentication-user read permission needed for revoked/disabled-user checks (`firebaseauth.users.get`; evaluate the Firebase Authentication Viewer role). Avoid project Owner/Editor roles for the runtime account. [Official authentication IAM permissions](https://docs.cloud.google.com/iam/docs/roles-permissions/firebaseauth).
2. Place its service-account credential JSON in a protected directory **outside the repository and API/web release directories**. Grant read access only to the API service identity and operators. Never paste it into chat, commit it, copy it into Angular assets or publish it through an API.
3. Copy `firebase-phone.example.json` to a protected runtime configuration location. Fill the Firebase Web app public configuration and the private credential-file path there. The Web API key identifies the Firebase project and is intentionally sent to the browser; it is not the Admin credential. Apply API restrictions appropriate to Firebase Authentication and the authorized website origins.
4. Set the API environment variable `IndiaWorks__FirebasePhone__ConfigurationFile` to that absolute configuration-file path. Missing/invalid enabled configuration fails startup; no production fallback is selected.
5. For staging, keep `RestrictRecipients: true`, and populate `AllowedPhoneSha256` with SHA-256 hashes of the approved E.164 test numbers, calculated privately. No raw test contacts belong in this file or release evidence. Public recipient restriction changes require explicit release/provider qualification.
6. Keep `Enabled: false` until project, credentials, recipient policy and the approved environment are ready. Set it true only through the qualified canonical release procedure. With Firebase enabled, legacy SMS/voice request endpoints reject requests instead of selecting an alternate sender. Email OTP remains separate.

`GET /api/auth/otp/firebase/config` exposes only enabled state and Firebase Web public identifiers; it never exposes credentials, paths, recipient hashes or Admin settings. Exchange responses are no-store and use stable validation/auth/unavailable/rate-limit codes. Exchanges are limited to ten attempts per minute per transport peer; qualify the actual reverse-proxy/client-IP behavior and shared-IP capacity before public activation. Do not trust arbitrary forwarding headers. Firebase reCAPTCHA, SMS-region policy and provider quotas additionally guard SMS sending.

## 3. Configure the frontend host

Set `FIREBASE_PHONE_AUTH_ENABLED=true` on the SSR host together with the approved API configuration. The SSR host then emits a CSP allowing the specific Google reCAPTCHA script/frame hosts and Firebase auth frames, without allowing inline/eval scripts. Merge this policy with any existing IIS/site CSP at the same release: conflicting duplicate CSP headers can block reCAPTCHA. The application stays on the existing Windows/API hosting architecture; Firebase Hosting is not required.

Browser SDK loading is lazy and browser-only. Missing/disabled configuration shows mobile sign-in unavailable and does not send a legacy SMS request. Email login remains available via its own existing flow. Consent is required before contacting Google to send an SMS.

## 4. Qualification and release

- Confirm the registered HTTPS staging hostname and public configuration match the intended Firebase project.
- Verify a fictional-number flow in the non-production project, then one approved real SMS delivery without recording the phone, code, ID token, refresh token or credential payload in evidence.
- Verify wrong/expired codes, blocked regions, resend/quota errors, reCAPTCHA retry, unavailable API, revoked/disabled Firebase users, recent phone authentication, and rejected Admin/persona/caller-ID spoofing.
- Verify first registration and repeat login reuse the same Jobleu account; check Candidate and Employer sessions, refresh/logout and tenant isolation.
- Verify narrow/mobile layouts, keyboard access, the consent control, navigation cancellation and CSP behavior on the actual HTTPS host.
- Record the canonical commit, successful producer, artifact digest, approved provider/configuration, target qualification and rollback receipt. Firebase is a provider change and does not clear the pre-existing release/marketplace holds. Never deploy this unmerged branch or replace a failed newer producer with an older successful artifact.

This document is the operational configuration owner for Firebase phone authentication. Project-specific values remain in protected runtime configuration rather than a second source-controlled environment file.

## Local implementation verification

- `dotnet build IndiaWorks.slnx -c Release --no-restore`: passed, zero warnings/errors.
- `dotnet test tests/IndiaWorks.Application.Tests -c Release --no-build`: 786 passed, zero failed/skipped.
- `dotnet test tests/IndiaWorks.IntegrationTests -c Release --no-build --filter "FullyQualifiedName~Rest.E01|FullyQualifiedName~ExposeEndpointTests|FullyQualifiedName~Security.ProductionSecurityIntegrationTests|FullyQualifiedName~Security.SecurityLogRedactionTests"`: 37 passed, zero failed/skipped. Firebase endpoint tests use the real isolated SQL fixture and a fake provider port; they do not prove Google delivery or Admin SDK connectivity.
- Changed-C# `dotnet format IndiaWorks.slnx --verify-no-changes --include <changed .cs files> --no-restore`: passed.
- `dotnet ef migrations has-pending-model-changes --project src/backend/IndiaWorks.Infrastructure --startup-project src/backend/IndiaWorks.Api --configuration Release --no-build`: no model changes.
- `cd src/web; npm test -- --watch=false`: 651 passed across 78 files, including Candidate/Employer session-store/redirect and Admin rejection checks. One intermediate run exposed a pre-existing shared-storage promotion fixture leak, corrected by explicit fixture isolation with unchanged assertions.
- `cd src/web; npm run lint; npm run build`: passed; existing bundle/component style budget warnings remain. `npm audit --omit=dev`: zero findings. Existing package versions were preserved; Firebase adds dependencies.
- Canonical working-set validation and backlog tests pass. The prior full integration result remains 565 passed / two unchanged release gates failed / zero skipped. Full marketplace browser E2E and actual Firebase authentication remain unqualified. These scoped results do not clear release NO GO.

## Protected-main PR reconciliation

The Firebase source is reconciled with the owner-authorized .NET 11 migration and preserved integration repairs. Current source/qualification evidence is owned by [the migration evidence](../evidence/iw8-279/dotnet11-migration.md). Original release-gate assertions remain identical to main and still fail on missing approval/zero-critical-defect evidence. Firebase runtime/project/HTTPS/SMS qualification is not supplied by these bounded local checks. Keep the provider disabled and release NO GO.
