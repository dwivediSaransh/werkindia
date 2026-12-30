from __future__ import annotations

import json
import sqlite3
import sys
import tempfile
import unittest
from contextlib import closing
from pathlib import Path


sys.path.insert(0, str(Path(__file__).resolve().parents[1]))

from hermes_session_guard import active_gateway_turn, latest_admission, owned_session


class HermesSessionGuardTests(unittest.TestCase):
    def setUp(self) -> None:
        self.temp = tempfile.TemporaryDirectory()
        self.db = Path(self.temp.name) / "state.db"
        with closing(sqlite3.connect(self.db)) as connection, connection:
            connection.executescript(
                """
                CREATE TABLE sessions (
                    id TEXT PRIMARY KEY, source TEXT NOT NULL, started_at REAL NOT NULL, ended_at REAL
                );
                CREATE TABLE session_admissions (
                    seq INTEGER PRIMARY KEY AUTOINCREMENT,
                    admission_id TEXT NOT NULL,
                    target_session_id TEXT NOT NULL,
                    status TEXT NOT NULL,
                    outcome TEXT,
                    owner_epoch INTEGER,
                    generation INTEGER
                );
                """
            )

    def tearDown(self) -> None:
        self.temp.cleanup()

    def _session(self, session_id: str, started_at: float, status: str) -> None:
        with closing(sqlite3.connect(self.db)) as connection, connection:
            connection.execute(
                "INSERT INTO sessions(id,source,started_at) VALUES(?,?,?)",
                (session_id, "cron", started_at),
            )
            connection.execute(
                """INSERT INTO session_admissions(
                       admission_id,target_session_id,status,outcome,owner_epoch,generation
                   ) VALUES(?,?,?,?,?,?)""",
                (f"a-{session_id}", session_id, status, None, 1, 1),
            )

    def test_nearest_session_is_owned_instead_of_later_retry(self) -> None:
        self._session("first", 101, "started")
        self._session("retry", 201, "started")

        session = owned_session(
            self.db,
            {"session_source": "cron", "started_at": 100},
        )

        self.assertEqual("first", session["id"])

    def test_usage_session_id_is_authoritative(self) -> None:
        self._session("first", 101, "started")
        self._session("retry", 201, "started")
        usage = Path(self.temp.name) / "usage.json"
        usage.write_text(json.dumps({"session_id": "retry"}), encoding="utf-8")

        session = owned_session(
            self.db,
            {"session_source": "cron", "started_at": 100, "usage_file": str(usage)},
        )

        self.assertEqual("retry", session["id"])

    def test_started_unknown_and_queued_admissions_inhibit_retry(self) -> None:
        for index, status in enumerate(("queued", "started", "unknown"), start=1):
            session_id = f"s-{index}"
            self._session(session_id, 100 + index, status)
            active = active_gateway_turn(self.db, {"gateway_session_id": session_id})
            self.assertEqual(status, active["admission"]["status"])

    def test_terminal_admission_allows_retry(self) -> None:
        self._session("done", 101, "started")
        with closing(sqlite3.connect(self.db)) as connection, connection:
            connection.execute(
                "UPDATE session_admissions SET status='terminal', outcome='completed'"
            )

        self.assertIsNone(active_gateway_turn(self.db, {"gateway_session_id": "done"}))
        self.assertEqual("completed", latest_admission(self.db, "done")["outcome"])


if __name__ == "__main__":
    unittest.main()
