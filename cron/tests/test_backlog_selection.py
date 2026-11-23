from __future__ import annotations

import sys
import unittest
from pathlib import Path


sys.path.insert(0, str(Path(__file__).resolve().parents[1]))

from backlog_lib import find_active_sprint, find_execution_sprint


def row(story_id: str, sprint: str, status: str, dependencies: str = "") -> dict[str, str]:
    return {
        "Story ID": story_id,
        "Sprint": sprint,
        "Status": status,
        "Dependencies": dependencies,
        "Priority": "P0",
    }


class BacklogSelectionTests(unittest.TestCase):
    def test_blocked_only_sprint_rolls_execution_forward(self) -> None:
        rows = [
            row("IW8-241", "Sprint 12", "BLOCKED"),
            row("IW8-244", "Sprint 13", "TODO"),
        ]

        self.assertEqual("Sprint 12", find_active_sprint(rows))
        self.assertEqual("Sprint 13", find_execution_sprint(rows))

    def test_earlier_eligible_todo_is_not_bypassed(self) -> None:
        rows = [
            row("IW8-241", "Sprint 12", "TODO"),
            row("IW8-244", "Sprint 13", "TODO"),
        ]

        self.assertEqual("Sprint 12", find_execution_sprint(rows))

    def test_in_progress_story_wins_over_later_todo(self) -> None:
        rows = [
            row("IW8-241", "Sprint 12", "BLOCKED"),
            row("IW8-244", "Sprint 13", "IN PROGRESS"),
            row("IW8-262", "Sprint 14", "TODO"),
        ]

        self.assertEqual("Sprint 13", find_execution_sprint(rows))

    def test_earliest_in_progress_sprint_wins_when_ledger_is_conflicted(self) -> None:
        rows = [
            row("IW8-244", "Sprint 13", "IN PROGRESS"),
            row("IW8-262", "Sprint 14", "IN PROGRESS"),
        ]

        self.assertEqual("Sprint 13", find_execution_sprint(rows))

    def test_unmet_todo_does_not_hide_later_executable_sprint(self) -> None:
        rows = [
            row("IW8-241", "Sprint 12", "BLOCKED"),
            row("IW8-245", "Sprint 13", "TODO", "IW8-244"),
            row("IW8-244", "Sprint 13", "BLOCKED"),
            row("IW8-262", "Sprint 14", "TODO"),
        ]

        self.assertEqual("Sprint 14", find_execution_sprint(rows))


if __name__ == "__main__":
    unittest.main()
