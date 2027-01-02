#!/usr/bin/env python3
"""Self-tests for controller/watchdog.py (no network or AI calls).

Run:  python controller/watchdog_test.py
"""

from __future__ import annotations

import json
import os
import tempfile
import threading
import time
import unittest
from datetime import datetime, timezone
from pathlib import Path

from watchdog import Watchdog

FAKE_LOOP = r'''
import json, os, pathlib, time
root = pathlib.Path.cwd()
hb = root / "controller" / "heartbeat.txt"
lock = root / "controller" / "loop.lock"
lock.write_text(json.dumps({"pid": os.getpid(), "started": "now"}), encoding="utf-8")
rounds = root / "logs" / "rounds.jsonl"
with rounds.open("a", encoding="utf-8") as handle:
    handle.write(json.dumps({"time": "2027-01-01T00:00:00+00:00", "task": "001-demo", "phase": "task", "round": 1, "decision": "CHANGES_REQUESTED"}) + "\n")
while True:
    payload = {"time": "now", "epoch": time.time(), "pid": os.getpid(), "phase": "task", "task": "001-demo"}
    hb.write_text(json.dumps(payload), encoding="utf-8")
    time.sleep(0.2)
'''


class WatchdogTests(unittest.TestCase):
    def make_root(self, base: Path) -> Path:
        root = base / "repo"
        (root / "controller").mkdir(parents=True)
        (root / "logs").mkdir()
        (root / "tasks" / "done").mkdir(parents=True)
        (root / "tasks" / "001-demo.md").write_text("# 001 - Demo\n\n## Goal\nDemo\n", encoding="utf-8")
        (root / "controller" / "loop.py").write_text(FAKE_LOOP, encoding="utf-8")
        (root / "game").mkdir()
        (root / "game" / "Demo.cs").write_text("class Demo {}\n", encoding="utf-8")
        return root

    def test_normal_check_then_kill_detected_restarted_and_stop(self):
        with tempfile.TemporaryDirectory() as temp:
            root = self.make_root(Path(temp))
            wd = Watchdog(root, check_interval=0.15, heartbeat_max_age=5.0, round_stale=60.0,
                          api_timeout=2.0)
            # Do not let the test hit the network if something unexpected escalates.
            wd.api_key = ""
            thread = threading.Thread(target=wd.run, daemon=True)
            thread.start()
            deadline = time.time() + 8
            while time.time() < deadline:
                log = root / "logs" / "watchdog.log"
                if log.exists() and "CHECK ok" in log.read_text(encoding="utf-8"):
                    break
                time.sleep(0.1)
            self.assertTrue((root / "logs" / "watchdog.log").exists())
            self.assertIn("CHECK ok", (root / "logs" / "watchdog.log").read_text(encoding="utf-8"))
            first_pid = wd.child.pid
            # Kill the loop on purpose: watchdog must detect, write an incident, and restart it.
            wd.child.kill()
            deadline = time.time() + 12
            incidents = root / "logs" / "incidents"
            restarted = False
            while time.time() < deadline:
                files = list(incidents.glob("*.md")) if incidents.exists() else []
                log_text = (root / "logs" / "watchdog.log").read_text(encoding="utf-8")
                if files and "EVENT kind=RESTART" in log_text and wd.child is not None and wd.child.pid != first_pid:
                    restarted = True
                    break
                time.sleep(0.1)
            self.assertTrue(restarted, "watchdog did not detect + restart the killed loop")
            incident_text = next(incidents.glob("*.md")).read_text(encoding="utf-8")
            self.assertIn("Failing checks", incident_text)
            self.assertIn("loop_process", incident_text)
            self.assertIn("Last 20 log lines", incident_text)
            self.assertIn("## Git status", incident_text)
            # STOP stops both watchdog and loop.
            (root / "STOP").write_text("", encoding="utf-8")
            thread.join(timeout=15)
            self.assertFalse(thread.is_alive(), "watchdog did not exit on STOP")
            self.assertTrue(wd.child is None or wd.child.poll() is not None)

    def test_ai_change_apply_and_safety(self):
        with tempfile.TemporaryDirectory() as temp:
            root = self.make_root(Path(temp))
            wd = Watchdog(root)
            incident = root / "logs" / "incidents" / "x.md"
            incident.parent.mkdir(parents=True, exist_ok=True)
            incident.write_text("# incident\n", encoding="utf-8")
            ok, detail = wd._apply_ai_changes(
                [{"action": "edit", "path": "game/Demo.cs", "search": "class Demo {}", "replace": "class Demo { int x; }"}],
                incident,
            )
            self.assertTrue(ok, detail)
            self.assertIn("int x;", (root / "game" / "Demo.cs").read_text(encoding="utf-8"))
            self.assertTrue((root / "logs" / "incidents" / "backups" / "x" / "game__Demo.cs").exists())
            ok, _ = wd._apply_ai_changes(
                [{"action": "write", "path": ".git/config", "content": "bad"}], incident
            )
            self.assertFalse(ok)
            ok, _ = wd._apply_ai_changes(
                [{"action": "edit", "path": "game/Demo.cs", "search": "missing", "replace": "x"}], incident
            )
            self.assertFalse(ok)

    def test_caps_counted_from_log(self):
        with tempfile.TemporaryDirectory() as temp:
            root = self.make_root(Path(temp))
            wd = Watchdog(root, max_restarts_per_hour=3, max_model_calls_per_hour=2, max_model_calls_per_day=5)
            stamp = datetime.now(timezone.utc).isoformat(timespec="seconds")
            (root / "logs" / "watchdog.log").write_text(
                "".join(f"{stamp} EVENT kind=RESTART pid=1 reason=test\n" for _ in range(2))
                + "".join(f"{stamp} EVENT kind=AI_CALL model=x attempt=1 incident=a.md\n" for _ in range(2)),
                encoding="utf-8",
            )
            self.assertEqual(wd.restarts_last_hour(), 2)
            self.assertEqual(wd.model_calls_last_hour(), 2)
            self.assertEqual(wd.model_calls_last_day(), 2)
            self.assertLess(wd.restarts_last_hour(), wd.max_restarts_per_hour)
            self.assertGreaterEqual(wd.model_calls_last_hour(), wd.max_model_calls_per_hour)

    def test_checks_detect_missing_task_and_merge_state(self):
        with tempfile.TemporaryDirectory() as temp:
            root = self.make_root(Path(temp))
            wd = Watchdog(root, heartbeat_max_age=1.0, round_stale=1.0)
            (root / "controller" / "heartbeat.txt").write_text(
                json.dumps({"epoch": time.time(), "pid": os.getpid(), "phase": "task", "task": "001-demo"}),
                encoding="utf-8",
            )
            failures, info = wd._check()
            # no child/external process is running, but task/disk/merge checks should pass
            self.assertFalse(any(item.startswith("task_file:") for item in failures), failures)
            (root / "tasks" / "001-demo.md").unlink()
            failures, _ = wd._check()
            self.assertTrue(any(item.startswith("task_file:") for item in failures), failures)
            (root / ".git").mkdir()
            (root / ".git" / "MERGE_HEAD").write_text("abc\n", encoding="utf-8")
            failures, _ = wd._check()
            self.assertTrue(any(item.startswith("git:") for item in failures), failures)


if __name__ == "__main__":
    unittest.main(verbosity=2)
