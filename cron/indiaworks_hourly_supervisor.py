"""Hourly supervisor for IndiaWorks Hermes automation.

Performs periodic health audit, waste detection, backlog progress tracking,
process and lock verification, and operator-visible reporting.
"""
from __future__ import annotations

import argparse
from datetime import datetime, timezone
import json
import os
from pathlib import Path
import subprocess
import sys
import time

# Ensure safe UTF-8 output on Windows consoles
if hasattr(sys.stdout, "reconfigure"):
    try:
        sys.stdout.reconfigure(encoding="utf-8", errors="replace")
    except Exception:
        pass

from backlog_lib import (
    blocking_summary_for_sprint,
    eligible_todo_rows,
    find_active_sprint,
    find_execution_sprint,
    format_blocking_summary,
    read_master,
    row_map,
)
from process_identity import alive, identity


DEFAULT_ROOT = Path(r"C:\Projects\IndiaWorks")
DEFAULT_HERMES_HOME = Path(r"C:\Users\DELL\AppData\Local\hermes")
DEFAULT_JOB_ID = "2f464807b97a"
DEFAULT_WATCHDOG_ID = "06ad1950449b"


def inspect_jobs(hermes_home: Path, job_id: str, watchdog_id: str) -> dict:
    jobs_file = hermes_home / "cron" / "jobs.json"
    status = {"runner": None, "watchdog": None, "alerts": []}
    if not jobs_file.exists():
        status["alerts"].append("jobs.json not found in Hermes home.")
        return status

    data = None
    last_exc = None
    for attempt in range(4):
        try:
            data = json.loads(jobs_file.read_text(encoding="utf-8"))
            break
        except Exception as exc:
            last_exc = exc
            time.sleep(0.3 * (attempt + 1))
    if data is None:
        status["alerts"].append(f"Failed to read Hermes jobs.json: {last_exc}")
        return status
    jobs = data.get("jobs", [])

    for j in jobs:
        if j.get("id") == job_id:
            status["runner"] = {
                "name": j.get("name"),
                "enabled": j.get("enabled", False),
                "state": j.get("state"),
                "schedule": j.get("schedule_display") or str(j.get("schedule")),
                "provider": j.get("provider"),
                "model": j.get("model"),
                "reasoning_effort": j.get("reasoning_effort"),
                "last_run_at": j.get("last_run_at"),
                "last_status": j.get("last_status"),
                "failure_streak": j.get("failure_streak", 0),
            }
            if j.get("model") and "solar-pro4:free" in str(j.get("model")):
                status["alerts"].append(
                    "Runner pinned to problematic promotional model: " + str(j.get("model"))
                )
            if j.get("provider") and not j.get("model"):
                status["alerts"].append(
                    f"Runner has provider '{j.get('provider')}' specified without a model; Hermes CLI requires both or neither."
                )
            if not j.get("enabled") or j.get("state") == "paused":
                status["alerts"].append("Story runner is DISABLED or PAUSED.")
        elif j.get("id") == watchdog_id:
            status["watchdog"] = {
                "name": j.get("name"),
                "enabled": j.get("enabled", False),
                "state": j.get("state"),
                "schedule": j.get("schedule_display") or str(j.get("schedule")),
                "last_run_at": j.get("last_run_at"),
                "last_status": j.get("last_status"),
                "failure_streak": j.get("failure_streak", 0),
            }
            if not j.get("enabled") or j.get("state") == "paused":
                status["alerts"].append("Continue watchdog is DISABLED or PAUSED.")

    return status


def inspect_lock_and_run(root: Path) -> dict:
    lock_path = root / ".hermes" / "run.lock"
    current_run = root / ".hermes" / "current-run"
    state_file = current_run / "EXECUTOR_STATE.json"

    result = {
        "locked": lock_path.exists(),
        "lock_info": None,
        "executor_live": False,
        "stale_lock": False,
        "executor_status": None,
        "elapsed_seconds": None,
        "alerts": [],
    }

    if state_file.exists():
        try:
            state = json.loads(state_file.read_text(encoding="utf-8"))
            result["executor_status"] = state.get("status")
            started_at = state.get("started_at")
            if started_at:
                result["elapsed_seconds"] = int(time.time() - started_at)
            executor = state.get("executor")
            if executor and isinstance(executor, dict):
                result["executor_live"] = alive(executor)
        except Exception as exc:
            result["alerts"].append(f"Unreadable EXECUTOR_STATE.json: {exc}")

    if lock_path.exists():
        try:
            lock = json.loads(lock_path.read_text(encoding="utf-8"))
            result["lock_info"] = lock
            if not result["executor_live"]:
                pid = int(lock.get("pid", 0))
                stamp = identity(pid)
                if stamp is None:
                    result["stale_lock"] = True
                    result["alerts"].append(f"run.lock held by dead PID {pid}; requires recovery.")
        except Exception as exc:
            result["alerts"].append(f"Unreadable run.lock: {exc}")

    return result


def audit_recent_runs(root: Path, window_seconds: int = 7200) -> dict:
    runs_dir = root / ".hermes" / "runs"
    recent = []
    now = time.time()

    if runs_dir.exists():
        for run_dir in sorted(runs_dir.iterdir(), key=lambda p: p.stat().st_mtime, reverse=True):
            if not run_dir.is_dir():
                continue
            mtime = run_dir.stat().st_mtime
            if now - mtime > window_seconds:
                continue
            res_file = run_dir / "RESULT.json"
            outcome = "UNKNOWN"
            story_id = None
            if res_file.exists():
                try:
                    res_data = json.loads(res_file.read_text(encoding="utf-8"))
                    outcome = res_data.get("outcome", "UNKNOWN")
                    story_id = res_data.get("story_id")
                except Exception:
                    pass
            recent.append({
                "dir": run_dir.name,
                "story_id": story_id,
                "outcome": outcome,
                "age_minutes": int((now - mtime) / 60),
            })

    return {
        "count": len(recent),
        "runs": recent[:10],
    }


def generate_supervisor_report(
    root: Path,
    hermes_home: Path,
    job_id: str,
    watchdog_id: str,
) -> str:
    now_utc = datetime.now(timezone.utc).strftime("%Y-%m-%d %H:%M:%S UTC")

    # 1. Backlog audit
    _, rows = read_master(root)
    oldest_incomplete_sprint = find_active_sprint(rows)
    execution_sprint = find_execution_sprint(rows)
    active_sprint = execution_sprint or oldest_incomplete_sprint
    all_sprint_rows = [r for r in rows if r["Sprint"] == active_sprint] if active_sprint else []
    done_count = sum(1 for r in all_sprint_rows if r["Status"] == "DONE")
    in_prog_rows = [r for r in all_sprint_rows if r["Status"] == "IN PROGRESS"]
    blocked_rows = [r for r in all_sprint_rows if r["Status"] == "BLOCKED"]
    blocked_holdovers = [
        r for r in rows
        if r["Status"] == "BLOCKED" and r["Sprint"] != active_sprint
    ]
    todo_rows = [r for r in all_sprint_rows if r["Status"] == "TODO"]
    eligible_todos = eligible_todo_rows(rows, active_sprint) if active_sprint else []

    total_done = sum(1 for r in rows if r["Status"] == "DONE")
    total_stories = len(rows)
    overall_pct = (total_done / total_stories * 100) if total_stories else 0
    sprint_pct = (done_count / len(all_sprint_rows) * 100) if all_sprint_rows else 100

    # 2. Lock & process state
    lock_state = inspect_lock_and_run(root)

    # 3. Jobs inspection
    jobs_state = inspect_jobs(hermes_home, job_id, watchdog_id)

    # 4. Recent runs
    recent_runs = audit_recent_runs(root, window_seconds=7200)

    # Compile alerts
    all_alerts = list(lock_state["alerts"]) + list(jobs_state["alerts"])
    if in_prog_rows and len(in_prog_rows) > 1:
        all_alerts.append(f"Multiple ({len(in_prog_rows)}) stories marked IN PROGRESS in {active_sprint}.")

    # Build markdown
    lines = []
    lines.append("# IndiaWorks Hermes Hourly Supervisor Report")
    lines.append(f"**Timestamp:** `{now_utc}` | **Repository:** `{root}`")
    lines.append("")

    # Section 1: Health & Alerts
    lines.append("## 1. System Health & Alerts")
    if all_alerts:
        for alert in all_alerts:
            lines.append(f"- **[ALERT]** {alert}")
    else:
        lines.append("- **[OK]** All systems healthy: No dead locks, no model configuration anomalies, watchdog active.")
    lines.append("")

    # Section 2: Active Sprint Progress
    lines.append("## 2. Sprint & Backlog Progress")
    if active_sprint:
        lines.append(
            f"- **Active Sprint:** `{active_sprint}` ({done_count}/{len(all_sprint_rows)} DONE - **{sprint_pct:.1f}%**)"
        )
        lines.append(f"- **Overall Project:** {total_done}/{total_stories} stories completed (**{overall_pct:.1f}%**)")
        lines.append(
            f"- **Status Breakdown:** `DONE`: {done_count} | `IN PROGRESS`: {len(in_prog_rows)} | `BLOCKED`: {len(blocked_rows)} | `TODO`: {len(todo_rows)}"
        )
        if in_prog_rows:
            lines.append("  - **In Progress:** " + ", ".join(f"`{r['Story ID']}`: {r['Title']}" for r in in_prog_rows))
        if blocked_rows:
            lines.append("  - **Blocked:** " + ", ".join(f"`{r['Story ID']}`: {r['Title']}" for r in blocked_rows))
        if oldest_incomplete_sprint != execution_sprint and execution_sprint:
            lines.append(
                f"  - **Blocked rollover:** `{oldest_incomplete_sprint}` remains incomplete; "
                f"execution continues in `{execution_sprint}`."
            )
        if blocked_holdovers:
            lines.append("  - **Blocked holdovers:** " + ", ".join(
                f"`{r['Story ID']}` ({r['Sprint']}): {r['Title']}" for r in blocked_holdovers
            ))
        if eligible_todos:
            lines.append("  - **Next Eligible TODOs:** " + ", ".join(f"`{r['Story ID']}`: {r['Title']}" for r in eligible_todos[:3]))
        elif not in_prog_rows and not blocked_rows and todo_rows:
            blocking_summary = blocking_summary_for_sprint(rows, active_sprint)
            lines.append(f"  - **Bottleneck:** {format_blocking_summary(blocking_summary)}")
    else:
        lines.append("- **[COMPLETE]** All sprints completed! Master backlog is 100% DONE.")
    lines.append("")

    # Section 3: Hermes Cron & Watchdog State
    lines.append("## 3. Hermes Automation Cadence")
    runner = jobs_state.get("runner")
    if runner:
        m_str = f"pinned `{runner['model']}`" if runner["model"] else "unpinned (auto)"
        lines.append(f"- **Story Runner (`{job_id}`):** `{runner['schedule']}` | State: `{runner['state']}` | Model: {m_str} | Last: `{runner['last_status']}`")
    else:
        lines.append(f"- **Story Runner (`{job_id}`):** Not found in Hermes configuration")

    watchdog = jobs_state.get("watchdog")
    if watchdog:
        lines.append(f"- **Watchdog (`{watchdog_id}`):** `{watchdog['schedule']}` | State: `{watchdog['state']}` | Last: `{watchdog['last_status']}`")
    else:
        lines.append(f"- **Watchdog (`{watchdog_id}`):** Not found in Hermes configuration")

    if lock_state["locked"]:
        story = (lock_state["lock_info"] or {}).get("story_id", "Unknown")
        live_str = "alive" if lock_state["executor_live"] else "dead"
        elapsed_str = f"{lock_state['elapsed_seconds']}s" if lock_state["elapsed_seconds"] else "n/a"
        lines.append(f"- **Current Lock:** Held for `{story}` | Executor PID: {live_str} | Elapsed: {elapsed_str}")
    else:
        lines.append("- **Current Lock:** Idle (no active lock held)")
    lines.append("")

    # Section 4: Recent Execution Activity
    lines.append(f"## 4. Execution Activity (Past 2 Hours: {recent_runs['count']} runs)")
    if recent_runs["runs"]:
        for r in recent_runs["runs"]:
            lines.append(f"- `{r['dir']}` | Story: `{r['story_id'] or 'None'}` | Outcome: **{r['outcome']}** ({r['age_minutes']}m ago)")
    else:
        lines.append("- No runs recorded in the last 2 hours.")
    lines.append("")

    # Section 5: Recommendations
    lines.append("## 5. Supervisor Recommendation")
    if all_alerts:
        lines.append("- [ACTION] Review active alerts above; address dead locks or model pinning before next runner fire.")
    elif in_prog_rows:
        lines.append(f"- [INFO] Allow runner and continue watchdog to proceed with `{in_prog_rows[0]['Story ID']}`.")
    elif eligible_todos:
        lines.append(f"- [INFO] Runner will pick up next eligible story `{eligible_todos[0]['Story ID']}` on next tick.")
    else:
        lines.append("- [INFO] System is steady.")

    return "\n".join(lines)


def main() -> int:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--root", type=Path, default=DEFAULT_ROOT)
    parser.add_argument("--hermes-home", type=Path, default=DEFAULT_HERMES_HOME)
    parser.add_argument("--job-id", default=DEFAULT_JOB_ID)
    parser.add_argument("--watchdog-id", default=DEFAULT_WATCHDOG_ID)
    parser.add_argument("--notify", action="store_true", help="Publish report to Hermes dedicated chat")
    parser.add_argument("--hermes-source", type=Path, help="Hermes agent source root for chat delivery")
    args = parser.parse_args()

    root = args.root.resolve()
    report = generate_supervisor_report(root, args.hermes_home, args.job_id, args.watchdog_id)

    # 1. Output to stdout
    print(report)

    # 2. Persist to repo
    supervisor_dir = root / ".hermes" / "supervisor"
    supervisor_dir.mkdir(parents=True, exist_ok=True)
    latest_file = root / ".hermes" / "SUPERVISOR_REPORT.md"
    latest_file.write_text(report, encoding="utf-8")

    stamp = datetime.now(timezone.utc).strftime("%Y%m%dT%H%M%SZ")
    archive_file = supervisor_dir / f"{stamp}-supervisor.md"
    archive_file.write_text(report, encoding="utf-8")

    # 3. Dedicated Hermes bot-chat delivery if requested
    if args.notify:
        try:
            source = args.hermes_source or (args.hermes_home / "hermes-agent")
            from hermes_output import publish
            publish(args.hermes_home, source, report)
        except Exception as exc:
            print(f"Warning: could not publish to Hermes output session: {exc}", file=sys.stderr)

    return 0


if __name__ == "__main__":
    raise SystemExit(main())
