# IndiaWorks Hermes Hourly Supervisor Runbook

The **IndiaWorks Hermes Hourly Supervisor** is the tier-3 monitoring and recovery authority in the IndiaWorks agentic development lifecycle.

## Overview & Architecture

```
+-------------------------------------------------------------------+
|               IndiaWorks Hermes 3-Tier Supervision                |
+-------------------------------------------------------------------+
|  Tier 1: Story Runner (2f464807b97a) - Every 15m                  |
|          Executes canonical story; captures checks and reports.   |
+-------------------------------------------------------------------+
|  Tier 2: Continue Watchdog (06ad1950449b) - Every 3m              |
|          Detects dead PIDs; retries in-progress story only.       |
+-------------------------------------------------------------------+
|  Tier 3: Hourly Supervisor - Every 60m                            |
|          Waste audit, circuit breaker, model hygiene, digest.     |
+-------------------------------------------------------------------+
```

## Responsibilities

1. **System Health & Anomaly Detection:**
   - Detects stale or orphaned `.hermes/run.lock` files held by dead PIDs.
   - Audits Hermes cron job definitions in `~/.hermes/cron/jobs.json`.
   - Flags when models are pinned to time-limited promotional free routes (e.g. `upstage/solar-pro4:free`, `nemotron-3-super`).
   - Verifies the continue watchdog is enabled and not silently paused.

2. **Sprint & Backlog Cadence:**
   - Tracks active sprint progress percentage and story completion velocity.
   - Identifies blockers, unmet dependencies, and next eligible `TODO` stories using `backlog_lib.py`.

3. **Waste & Runaway Prevention:**
   - Evaluates consecutive failure streaks across `.hermes/runs/` and `.hermes/executor-logs/`.
   - Detects repeated failed checks with zero delivery files changed.

4. **Operator Visibility:**
   - Emits a structured markdown digest to stdout (captured by Hermes cron delivery).
   - Updates `.hermes/SUPERVISOR_REPORT.md` and preserves timestamped archives under `.hermes/supervisor/`.
   - Optionally publishes to dedicated Hermes session `indiaworks_cron_output`.

## CLI Usage

Run manually at any time:

```powershell
python cron/indiaworks_hourly_supervisor.py --root . --notify
```

Arguments:
- `--root <path>`: Root repository directory (default: `C:\Projects\IndiaWorks`).
- `--hermes-home <path>`: Hermes home directory (default: `C:\Users\DELL\AppData\Local\hermes`).
- `--job-id <id>`: Story runner job ID (default: `2f464807b97a`).
- `--watchdog-id <id>`: Continue watchdog job ID (default: `06ad1950449b`).
- `--notify`: Post report directly to the Hermes `indiaworks_cron_output` chat session.

## Hermes Cron Registration

The supervisor is registered as a no-agent recurring script job:

```powershell
hermes cron create "every 60m" --name "IndiaWorks - hourly supervisor" --script "indiaworks_hourly_supervisor.py" --no-agent --workdir "C:\Projects\IndiaWorks" --deliver "local,bot-chat"
```
