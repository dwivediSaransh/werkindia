"""Read-only ownership checks for Hermes gateway turns started by story automation."""
from __future__ import annotations

import json
import sqlite3
from contextlib import closing
from pathlib import Path


ACTIVE_ADMISSION_STATUSES = frozenset({"queued", "started", "unknown"})


def _usage_session_id(execution: dict) -> str | None:
    usage = execution.get("usage_file")
    if not usage:
        return None
    path = Path(usage)
    if not path.is_file():
        return None
    try:
        value = json.loads(path.read_text(encoding="utf-8")).get("session_id")
    except (OSError, ValueError, TypeError):
        return None
    return value if isinstance(value, str) and value else None


def owned_session(db_path: Path, execution: dict) -> dict | None:
    """Return the gateway session owned by one executor, never a later retry.

    The usage record is authoritative when available. During a disconnected turn it
    may not exist yet, so the nearest session started after the executor is used.
    Ordering ascending is intentional: descending can attach an older run to a later
    retry and was the cause of overlapping IW8-244 agents.
    """
    if not db_path.is_file():
        return None
    session_id = execution.get("gateway_session_id") or _usage_session_id(execution)
    with closing(sqlite3.connect(f"file:{db_path.as_posix()}?mode=ro", uri=True, timeout=2)) as connection:
        connection.row_factory = sqlite3.Row
        if session_id:
            row = connection.execute(
                "SELECT id, started_at, ended_at FROM sessions WHERE id=?",
                (session_id,),
            ).fetchone()
        elif execution.get("session_source") and execution.get("started_at"):
            row = connection.execute(
                """SELECT id, started_at, ended_at
                   FROM sessions
                   WHERE source=? AND started_at>=? AND started_at<=?
                   ORDER BY started_at ASC LIMIT 1""",
                (
                    execution["session_source"],
                    float(execution["started_at"]) - 2,
                    float(execution["started_at"]) + 300,
                ),
            ).fetchone()
        else:
            return None
        return dict(row) if row else None


def latest_admission(db_path: Path, session_id: str) -> dict | None:
    """Return the latest durable turn admission for a gateway session."""
    if not db_path.is_file() or not session_id:
        return None
    with closing(sqlite3.connect(f"file:{db_path.as_posix()}?mode=ro", uri=True, timeout=2)) as connection:
        connection.row_factory = sqlite3.Row
        row = connection.execute(
            """SELECT admission_id, status, outcome, owner_epoch, generation
               FROM session_admissions
               WHERE target_session_id=?
               ORDER BY seq DESC LIMIT 1""",
            (session_id,),
        ).fetchone()
        return dict(row) if row else None


def active_gateway_turn(db_path: Path, execution: dict) -> dict | None:
    """Return session/admission details only while gateway work may still mutate files."""
    session = owned_session(db_path, execution)
    if not session:
        return None
    admission = latest_admission(db_path, session["id"])
    if not admission or admission.get("status") not in ACTIVE_ADMISSION_STATUSES:
        return None
    return {"session": session, "admission": admission}
