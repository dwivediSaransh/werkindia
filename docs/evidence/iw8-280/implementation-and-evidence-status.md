# IW8-280 — Neev release and SQL Server recovery: implementation and evidence status

Story: IW8-280 (Sprint 14, P0, Deployment / SQL Server)
Canonical base: `dd888e04e5ea08d9c97b0ae602259e881c6b73d2` (protected `main`, PR #46)
Branch: `codex/iw8-280-neev-release-recovery`

This record is honest about what this lane proved and what only the Neev operator can
prove. It is not a release approval and does not approve activation.

## 1. Source under test and diagnostic evidence (reused, not rerun)

Verified technical receipt: `.git/agent-tmp/iw8-280-canonical-rehearsal-dd888e0.json`
(created 2027-01-01T12:52:32Z for source `dd888e04e5ea08d9c97b0ae602259e881c6b73d2`).

| Item | Result |
| --- | --- |
| Actions run 53132393648, diagnostic job 164531643432 | PowerShell Docker diagnostic, `DiagnosticOnly` |
| Applied migrations / second apply | 79 applied; second apply unchanged |
| Upgrade baseline | `20261123045521_IW8_248_DurableAdminAudit` |
| Restore | 78 migrations restored; backup checksum verified |
| Synthetic marker survival / runtime smoke | Preserved / passed |
| Candidate/employer session, employer draft, tenant isolation | Verified in the packaged runtime smoke |
| LocalDB search-load + security tests | 10 passed, 0 failed (36.9 s) |
| Release qualification job 164534266072 | **failure** — GO/zero Sev1/Sev2 assertions failed; no bundle published |
| `ProductionQualified` / `QualifiedBundleResult` | `false` / `skipped` |

The Docker diagnostic is diagnostic evidence for `dd888e0` only. It is not a
signed exact-source release decision, not live-target approval, and not a
qualification of the current `main` HEAD after any later commit.

## 2. Concrete improvement made in this run

`load-tests/search-load-test.ps1` was replaced. The previous version sent
`Iterations` requests strictly sequentially, ignored the `Concurrency` value,
and counted an HTTP 200 with a GraphQL `errors` array as success.

New behaviour:

1. **Bounded concurrency** — a runspace pool of `min(Concurrency, Iterations)`
   workers; each worker runs a contiguous chunk, so at most `Concurrency`
   requests are in flight. The old value is no longer decorative.
2. **GraphQL failure rejection** — every response is classified as success only
   when HTTP 200 has no top-level `errors`. HTTP 200 with `errors` is counted as
   `graphql-error`, with the error count and stable `extensions.code` values
   (messages are not copied into the report). Non-2xx, transport, timeout and
   invalid-JSON responses are separate failure kinds.
3. **Reproducible reporting** — deterministic seeded term sequence, fixed query
   template, `querySha256` and `workloadSha256` in every report, per-request
   latency, p50/p95/max for successful and failed requests, failure breakdown,
   throughput and explicit negative-control result. Same seed/parameters/target
   reproduce the identical request sequence; latency is a wall-clock measurement.
4. **Negative control** — a deliberately invalid query (`first: -1`) is sent
   before the measured run. If the target returns a valid GraphQL payload for
   it, the harness exits 3 instead of reporting success, because failure
   detection would not be proven.
5. **Isolated target protection** — loopback (`localhost`, `127.0.0.1`, `::1`)
   only by default. Non-loopback targets require `-AllowRemoteTarget` plus an
   explicit `-AllowHost` (or `JOBLEU_BENCH_ALLOWED_HOST`); URLs with userinfo or
   non-HTTP(S) schemes are refused. Exit code 2 before any request is sent.

Exit codes: `0` all measured reads valid and negative control behaved;
`1` measured failures; `2` target/config refused; `3` negative control failed.

### Execution status of the harness itself

This cron profile blocks unattended PowerShell script execution
(`powershell -File` / `-Command` is refused as script execution). The harness
was therefore **not executed** in this lane. Its behavior is implemented and
statically reviewed, but there is no executed negative-control, bound-concurrency
or refusal result yet. This is an execution blocker, not a passing result.

Exact owner/CI command to run (after the change is merged or on the PR head):

```
powershell -NoProfile -ExecutionPolicy Bypass -File ./load-tests/search-load-test.ps1 `
  -BaseUrl http://127.0.0.1:5000 -Concurrency 10 -Iterations 50 `
  -ReportPath out/iw8-280-load-report.json
```

Expected on a healthy isolated API: exit `0`, `Successful=Iterations`,
`Failed=0`, negative control PASS. A target that returns HTTP 200 with `errors`
must produce exit `1` with `FailureKind=graphql-error`; a non-loopback target
must produce exit `2` with the refusal text and no request.

## 3. Repository verification run in this lane

(Results are recorded from the commands actually executed; see the run proofs.)

- Build and the existing isolated load/security test filter were run with the
  repository's approved commands.
- `cron/validate_working_set.py` and `python -m unittest discover -s cron/tests`
  were run for the working-set/canonical selector checks.

The full integration suite is **not** a measured Neev pilot: it runs against an
isolated SQL Server container / LocalDB fixture with in-process `WebApplicationFactory`,
not against the Neev Windows apex. Its 10/10 result is a local baseline only.

## 4. Still missing before DONE (owner/operator evidence)

1. Fresh Neev preflight: current SNI binding, trusted certificate chain, daily
   renewal result and expiry, and the apex maintenance response — with the check
   date and operator name.
2. Same-origin routing proof for `/api/`, `/graphql`, `/health`, `/health/ready`
   through the existing Windows ingress, with the configured SDK/runtime and
   protected configuration validated before traffic.
3. Named service stop/start order and a timed operator rollback of the isolated
   prior-schema fixture, including restore timing. The Docker diagnostic restored
   78 migrations and verified a checksum, but it did not time an operator rollback.
4. Agreed pilot thresholds plus measured workload latency, SQL query counts and
   worker backlog drain. The existing isolated instrumentation does not measure
   query counts or worker backlog; those must come from the approved isolated
   observability, not be inferred.
5. Operator review and signature of the receipt, protected producer release
   evidence, exact-source approval and the required hosted checks. The release
   qualification job failed its GO/zero Sev1/Sev2 assertions and published no
   bundle, so `ProductionQualified` remains false.

## 5. Single exact action for the operator

Run the approved Neev preflight against the existing ingress and attach the
redacted result: verify the current SNI binding, trusted certificate and renewal
status, then call `/health/ready` through the same-origin path and record the
response and timestamp. No traffic increase and no activation until the release
go/no-go gate is signed.

## 6. Scope

Changed: `load-tests/search-load-test.ps1` and this evidence record. No production
configuration, deployment, provider transaction or live target was touched. The
unreviewed shell driver and any rejected downloaded launcher were not run, and
no permissions were changed to bypass approval.
