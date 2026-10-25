# IndiaWorks Production Deployment and Smoke-Test Checklist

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
