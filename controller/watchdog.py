#!/usr/bin/env python3
"""Watchdog for the Writer/Reviewer loop.

Run from the repository root:  python controller/watchdog.py

The watchdog starts controller/loop.py in a separate process, checks its
health every 5 seconds, and appends one line per normal check to
logs/watchdog.log. It never calls an AI model on a normal check.

Escalation (see README):
  1. two consecutive failed checks -> write logs/incidents/<time>.md and try
     one automatic fix (restart loop / clear stale lock / restore task file)
  2. if still failing -> call the Writer model once with the incident, apply
     its fix, restart the loop, log the result
  3. if two AI-assisted fixes fail in a row -> stop the loop, write
     logs/blocked.txt, and exit

Safety caps: 20 restarts/hour, 10 model calls/hour, 100 model calls/day.
STOP in the repository root stops both the watchdog and the loop.
"""

from __future__ import annotations

import argparse
import json
import os
import re
import shutil
import signal
import subprocess
import sys
import time
import urllib.error
import urllib.request
from datetime import datetime, timezone
from pathlib import Path
from typing import Any

WRITER_MODEL = "nvidia/nemotron-3-ultra-550b-a55b"
DEFAULT_BASE_URL = "https://integrate.api.nvidia.com/v1"

CHECK_INTERVAL_SECONDS = 5.0
HEARTBEAT_MAX_AGE_SECONDS = 180.0
ROUND_STALE_SECONDS = 900.0
BUILD_GATE_ROUND_STALE_SECONDS = 3 * 3600.0
STARTUP_GRACE_SECONDS = 12.0
RECOVERY_SECONDS = 600.0
MIN_FREE_DISK_BYTES = 2 * 1024 ** 3

MAX_RESTARTS_PER_HOUR = 20
MAX_MODEL_CALLS_PER_HOUR = 10
MAX_MODEL_CALLS_PER_DAY = 100
FAILURES_TO_ESCALATE = 2
MAX_AI_FIX_ATTEMPTS_PER_EPISODE = 2

MAX_AI_FILE_CHARS = 500_000
MAX_INCIDENT_CHARS = 40_000
API_TIMEOUT_SECONDS = 120.0

ALLOWED_AI_PREFIXES = ("controller/", "tasks/", "game/")
MERGE_MARKERS = (
    "MERGE_HEAD",
    "REBASE_HEAD",
    "CHERRY_PICK_HEAD",
    "REVERT_HEAD",
    "BISECT_LOG",
    "rebase-merge",
    "rebase-apply",
)


def utc_now() -> str:
    return datetime.now(timezone.utc).isoformat(timespec="seconds")


def one_line(text: Any, limit: int = 500) -> str:
    value = re.sub(r"\s+", " ", str(text or "")).strip()
    return value if len(value) <= limit else value[: limit - 3].rstrip() + "..."


def pid_alive(pid: int) -> bool:
    if not isinstance(pid, int) or pid <= 0:
        return False
    if os.name == "nt":
        try:
            import ctypes
            kernel32 = ctypes.windll.kernel32
            handle = kernel32.OpenProcess(0x1000, False, pid)
            if not handle:
                return False
            try:
                code = ctypes.c_ulong()
                if not kernel32.GetExitCodeProcess(handle, ctypes.byref(code)):
                    return False
                return code.value == 259
            finally:
                kernel32.CloseHandle(handle)
        except Exception:
            return False
    try:
        os.kill(pid, 0)
        return True
    except ProcessLookupError:
        return False
    except PermissionError:
        return True
    except OSError:
        return False


class Watchdog:
    def __init__(
        self,
        root: Path,
        *,
        check_interval: float = CHECK_INTERVAL_SECONDS,
        heartbeat_max_age: float = HEARTBEAT_MAX_AGE_SECONDS,
        round_stale: float = ROUND_STALE_SECONDS,
        build_stale: float = BUILD_GATE_ROUND_STALE_SECONDS,
        min_free_disk: int = MIN_FREE_DISK_BYTES,
        max_restarts_per_hour: int = MAX_RESTARTS_PER_HOUR,
        max_model_calls_per_hour: int = MAX_MODEL_CALLS_PER_HOUR,
        max_model_calls_per_day: int = MAX_MODEL_CALLS_PER_DAY,
        api_key: str | None = None,
        base_url: str | None = None,
        writer_model: str = WRITER_MODEL,
        api_timeout: float = API_TIMEOUT_SECONDS,
    ):
        self.root = Path(root).resolve()
        self.check_interval = float(check_interval)
        self.heartbeat_max_age = float(heartbeat_max_age)
        self.round_stale = float(round_stale)
        self.build_stale = float(build_stale)
        self.min_free_disk = int(min_free_disk)
        self.max_restarts_per_hour = int(max_restarts_per_hour)
        self.max_model_calls_per_hour = int(max_model_calls_per_hour)
        self.max_model_calls_per_day = int(max_model_calls_per_day)
        self.api_key = api_key if api_key is not None else os.environ.get("NVIDIA_API_KEY", "").strip()
        self.base_url = (base_url or os.environ.get("NVIDIA_BASE_URL", DEFAULT_BASE_URL)).rstrip("/")
        self.writer_model = writer_model
        self.api_timeout = float(api_timeout)

        self.controller_dir = self.root / "controller"
        self.logs_dir = self.root / "logs"
        self.incidents_dir = self.logs_dir / "incidents"
        self.rounds_path = self.logs_dir / "rounds.jsonl"
        self.blocked_path = self.logs_dir / "blocked.txt"
        self.watchdog_log = self.logs_dir / "watchdog.log"
        self.loop_log = self.logs_dir / "loop.out"
        self.heartbeat_path = self.controller_dir / "heartbeat.txt"
        self.lock_path = self.controller_dir / "loop.lock"
        self.stop_path = self.root / "STOP"

        self.child: subprocess.Popen[bytes] | None = None
        self.external_pid: int | None = None
        self.child_started_at = 0.0
        self.blocked = False

        self.fail_count = 0
        self.pass_streak = 0
        self.episode_auto_fix_done = False
        self.episode_ai_attempts = 0
        self.episode_healthy_since: float | None = None
        self.new_round_since_escalation = False
        self.last_round_signature: tuple[int, int] | None = None
        self.last_round_seen_at = time.monotonic()
        self.last_round_desc = "none"
        self._started_once = False

    # ---------- logging / event history ----------

    def log(self, message: str) -> None:
        self.logs_dir.mkdir(parents=True, exist_ok=True)
        line = f"{utc_now()} {message}"
        try:
            with self.watchdog_log.open("a", encoding="utf-8", newline="\n") as handle:
                handle.write(line + "\n")
        except OSError:
            pass
        print(line, flush=True)

    def _event_times(self, kinds: tuple[str, ...]) -> list[datetime]:
        if not self.watchdog_log.exists():
            return []
        times: list[datetime] = []
        pattern = re.compile(r"^(\S+) EVENT kind=(\w+)")
        try:
            with self.watchdog_log.open("r", encoding="utf-8", errors="replace") as handle:
                for line in handle:
                    match = pattern.match(line)
                    if not match or match.group(2) not in kinds:
                        continue
                    try:
                        stamp = datetime.fromisoformat(match.group(1))
                    except ValueError:
                        continue
                    if stamp.tzinfo is None:
                        stamp = stamp.replace(tzinfo=timezone.utc)
                    times.append(stamp)
        except OSError:
            return []
        return times

    def _count_events(self, kinds: tuple[str, ...], window_seconds: float) -> int:
        now = datetime.now(timezone.utc)
        return sum(1 for stamp in self._event_times(kinds) if (now - stamp).total_seconds() <= window_seconds)

    def restarts_last_hour(self) -> int:
        return self._count_events(("RESTART",), 3600)

    def model_calls_last_hour(self) -> int:
        return self._count_events(("AI_CALL",), 3600)

    def model_calls_last_day(self) -> int:
        return self._count_events(("AI_CALL",), 86400)

    # ---------- loop process management ----------

    def _read_lock_pid(self) -> int | None:
        try:
            data = json.loads(self.lock_path.read_text(encoding="utf-8"))
            pid = int(data.get("pid", 0))
            return pid if pid > 0 else None
        except (OSError, ValueError, TypeError, json.JSONDecodeError):
            return None

    def _clear_stale_lock(self) -> bool:
        if not self.lock_path.exists():
            return False
        pid = self._read_lock_pid()
        if pid is not None and pid_alive(pid):
            return False
        try:
            self.lock_path.unlink()
        except OSError:
            return False
        return True

    def _write_loop_log_header(self, reason: str) -> None:
        self.logs_dir.mkdir(parents=True, exist_ok=True)
        try:
            with self.loop_log.open("a", encoding="utf-8", newline="\n") as handle:
                handle.write(f"\n=== watchdog spawn {utc_now()} reason={reason} ===\n")
        except OSError:
            pass

    def spawn_loop(self, reason: str) -> None:
        self._write_loop_log_header(reason)
        loop_script = self.controller_dir / "loop.py"
        if not loop_script.exists():
            self.log(f"EVENT kind=SPAWN_FAILED reason={reason} detail=controller/loop.py missing")
            return
        kwargs: dict[str, Any] = {
            "cwd": str(self.root),
            "stdin": subprocess.DEVNULL,
            "stdout": None,
            "stderr": subprocess.STDOUT,
        }
        if os.name == "nt":
            kwargs["creationflags"] = getattr(subprocess, "CREATE_NEW_PROCESS_GROUP", 0)
        else:
            kwargs["start_new_session"] = True
        handle = self.loop_log.open("ab")
        try:
            kwargs["stdout"] = handle
            proc = subprocess.Popen([sys.executable, "-u", str(loop_script)], **kwargs)
        except OSError as exc:
            self.log(f"EVENT kind=SPAWN_FAILED reason={reason} detail={one_line(exc, 200)}")
            return
        finally:
            handle.close()
        self.child = proc
        self.external_pid = None
        self.child_started_at = time.monotonic()
        self.last_round_seen_at = time.monotonic()
        self._started_once = True
        kind = "LOOP_START" if reason == "initial" else "RESTART"
        self.log(f"EVENT kind={kind} pid={proc.pid} reason={reason}")

    def _signal_pid(self, pid: int, force: bool = False) -> None:
        if pid <= 0:
            return
        if os.name == "nt":
            command = ["taskkill", "/PID", str(pid), "/T"]
            if force:
                command.append("/F")
            try:
                subprocess.run(command, capture_output=True, timeout=10, check=False)
            except (OSError, subprocess.TimeoutExpired):
                pass
            return
        sig = signal.SIGKILL if force else signal.SIGTERM
        try:
            os.killpg(pid, sig)
        except (ProcessLookupError, PermissionError, OSError):
            try:
                os.kill(pid, sig)
            except (ProcessLookupError, PermissionError, OSError):
                pass

    def stop_loop(self, reason: str, wait_for_stop_file: bool = False) -> None:
        child = self.child
        external = self.external_pid
        if wait_for_stop_file:
            deadline = time.monotonic() + 5.0
            while time.monotonic() < deadline:
                child_alive = child is not None and child.poll() is None
                external_alive = external is not None and pid_alive(external)
                if not child_alive and not external_alive:
                    break
                time.sleep(0.2)
        if child is not None and child.poll() is None:
            self._signal_pid(child.pid, force=True)
            try:
                child.wait(timeout=5)
            except subprocess.TimeoutExpired:
                pass
        if external is not None and pid_alive(external):
            self._signal_pid(external, force=True)
            deadline = time.monotonic() + 5.0
            while time.monotonic() < deadline and pid_alive(external):
                time.sleep(0.2)
        self.child = None
        self.external_pid = None
        self._clear_stale_lock()
        self.log(f"EVENT kind=LOOP_STOPPED reason={reason}")

    def restart_loop(self, reason: str) -> bool:
        if self.restarts_last_hour() >= self.max_restarts_per_hour:
            self.stop_and_block(
                f"watchdog restart cap reached ({self.max_restarts_per_hour}/hour); "
                f"last reason={reason}"
            )
            return False
        self.stop_loop(reason)
        self._clear_stale_lock()
        self.spawn_loop(reason)
        return self.child is not None

    def stop_and_block(self, reason: str) -> None:
        if self.blocked:
            return
        self.blocked = True
        self.stop_loop("watchdog_blocked")
        self.logs_dir.mkdir(parents=True, exist_ok=True)
        try:
            with self.blocked_path.open("a", encoding="utf-8", newline="\n") as handle:
                handle.write(f"[{utc_now()}] watchdog: {one_line(reason, 1200)}\n\n")
        except OSError:
            pass
        self.log(f"EVENT kind=BLOCKED reason={one_line(reason, 400)}")

    # ---------- health checks ----------

    def _read_heartbeat(self) -> tuple[dict[str, Any], float | None]:
        if not self.heartbeat_path.exists():
            return {}, None
        try:
            data = json.loads(self.heartbeat_path.read_text(encoding="utf-8"))
            if not isinstance(data, dict):
                data = {}
        except (OSError, ValueError, json.JSONDecodeError):
            data = {}
        age: float | None = None
        try:
            epoch = float(data.get("epoch"))
            age = max(0.0, time.time() - epoch)
        except (TypeError, ValueError):
            try:
                age = max(0.0, time.time() - self.heartbeat_path.stat().st_mtime)
            except OSError:
                age = None
        return data, age

    def _read_rounds(self) -> tuple[int, str]:
        if not self.rounds_path.exists():
            return 0, "none"
        try:
            with self.rounds_path.open("rb") as handle:
                data = handle.read()
            all_lines = [line for line in data.splitlines() if line.strip()]
            if all_lines:
                try:
                    entry = json.loads(all_lines[-1].decode("utf-8", errors="replace"))
                    desc = (
                        f"{entry.get('time', '?')} task={entry.get('task', '?')} "
                        f"phase={entry.get('phase', '?')} round={entry.get('round', '?')} "
                        f"decision={entry.get('decision', '?')}"
                    )
                except (ValueError, TypeError, json.JSONDecodeError):
                    desc = one_line(all_lines[-1].decode("utf-8", errors="replace"), 180)
            else:
                desc = "empty"
            return len(all_lines), desc
        except OSError:
            return 0, "unreadable"

    def _merge_state(self) -> str:
        git_dir = self.root / ".git"
        if git_dir.is_file():
            try:
                first = git_dir.read_text(encoding="utf-8", errors="replace").strip()
                if first.lower().startswith("gitdir:"):
                    candidate = Path(first.split(":", 1)[1].strip())
                    git_dir = candidate if candidate.is_absolute() else (self.root / candidate)
            except OSError:
                pass
        found = [name for name in MERGE_MARKERS if (git_dir / name).exists()]
        try:
            completed = subprocess.run(
                ["git", "diff", "--name-only", "--diff-filter=U"],
                cwd=self.root, capture_output=True, text=True, timeout=15,
            )
            conflicts = [line.strip() for line in completed.stdout.splitlines() if line.strip()]
            if conflicts:
                found.append("unmerged:" + ",".join(conflicts[:5]))
        except (OSError, subprocess.TimeoutExpired):
            pass
        return "; ".join(found)

    def _check_task_file(self, task: str, phase: str) -> tuple[bool, str]:
        if (not task or task == "-" or task == "planning" or phase in ("planning", "startup")
                or task.startswith("improvement-")):
            return True, f"no task file required (phase={phase or '?'} task={task or '-'})"
        pending = self.root / "tasks" / f"{task}.md"
        done = self.root / "tasks" / "done" / f"{task}.md"
        if done.exists():
            return True, f"done/{task}.md"
        if pending.exists():
            try:
                if pending.stat().st_size == 0:
                    return False, f"tasks/{task}.md is empty or half-written"
                text = pending.read_text(encoding="utf-8", errors="replace")
            except OSError as exc:
                return False, f"tasks/{task}.md unreadable: {one_line(exc, 120)}"
            if not any(line.startswith("# ") for line in text.splitlines()[:5]):
                return False, f"tasks/{task}.md is missing its markdown heading (half-written?)"
            return True, f"tasks/{task}.md"
        return False, f"current task file missing: tasks/{task}.md"

    def _check(self) -> tuple[list[str], dict[str, Any]]:
        now_mono = time.monotonic()
        failures: list[str] = []
        info: dict[str, Any] = {}

        if self.child is not None:
            pid = self.child.pid
            alive = self.child.poll() is None
        else:
            pid = self.external_pid or 0
            alive = pid_alive(pid) if pid else False
            if not alive:
                self.external_pid = None
        info["pid"] = pid
        info["alive"] = alive
        if not alive:
            failures.append(f"loop_process: not running (pid={pid or 'none'})")

        hb, hb_age = self._read_heartbeat()
        info["heartbeat"] = hb
        info["hb_age"] = hb_age
        grace = (self._started_once and (now_mono - self.child_started_at) <= STARTUP_GRACE_SECONDS)
        if hb_age is None:
            if not grace:
                failures.append("heartbeat: controller/heartbeat.txt is missing or unreadable")
        else:
            if hb_age > self.heartbeat_max_age:
                if not grace:
                    failures.append(f"heartbeat: stale ({hb_age:.0f}s old > {self.heartbeat_max_age:.0f}s)")
            hb_pid = hb.get("pid")
            if isinstance(hb_pid, int) and pid and hb_pid != pid and not grace:
                failures.append(f"heartbeat: pid {hb_pid} does not match loop pid {pid}")

        rounds_lines, rounds_desc = self._read_rounds()
        try:
            stat = self.rounds_path.stat()
            signature: tuple[int, int] | None = (stat.st_size, stat.st_mtime_ns)
        except OSError:
            signature = None
        if signature != self.last_round_signature:
            self.last_round_signature = signature
            self.last_round_seen_at = now_mono
        self.last_round_desc = rounds_desc
        info["rounds_lines"] = rounds_lines
        info["last_round"] = rounds_desc
        phase = str(hb.get("phase", "")) if hb else ""
        task = str(hb.get("task", "-")) if hb else "-"
        stale_limit = self.build_stale if phase.startswith("build") else self.round_stale
        round_age = now_mono - self.last_round_seen_at
        info["round_age"] = round_age
        if round_age > stale_limit:
            failures.append(f"rounds: no new round for {round_age:.0f}s > {stale_limit:.0f}s")

        merge = self._merge_state()
        info["merge"] = merge
        if merge:
            failures.append(f"git: unresolved merge state ({merge})")

        task_ok, task_msg = self._check_task_file(task, phase)
        info["task_check"] = task_msg
        if not task_ok:
            failures.append(f"task_file: {task_msg}")

        try:
            free = shutil.disk_usage(self.root).free
        except OSError:
            free = 0
        info["disk_free"] = free
        if free <= self.min_free_disk:
            failures.append(f"disk: free {free / 1024 ** 3:.2f} GB <= {self.min_free_disk / 1024 ** 3:.2f} GB")

        info["phase"] = phase
        info["task"] = task
        return failures, info

    # ---------- incidents, auto-fix, AI escalation ----------

    def _git_text(self, *args: str, timeout: float = 20.0) -> str:
        try:
            completed = subprocess.run(
                ["git", *args], cwd=self.root, capture_output=True,
                text=True, encoding="utf-8", errors="replace", timeout=timeout,
            )
            return (completed.stdout + completed.stderr).strip()
        except (OSError, subprocess.TimeoutExpired) as exc:
            return f"(git failed: {one_line(exc, 160)})"

    def _tail_lines(self, path: Path, count: int) -> list[str]:
        if not path.exists():
            return []
        try:
            with path.open("r", encoding="utf-8", errors="replace") as handle:
                lines = handle.readlines()
            return [line.rstrip("\r\n") for line in lines[-count:]]
        except OSError:
            return []

    def write_incident(self, failures: list[str], info: dict[str, Any]) -> Path:
        self.incidents_dir.mkdir(parents=True, exist_ok=True)
        now = datetime.now(timezone.utc)
        stem = now.strftime("%Y%m%dT%H%M%SZ")
        path = self.incidents_dir / f"{stem}.md"
        counter = 2
        while path.exists():
            path = self.incidents_dir / f"{stem}-{counter}.md"
            counter += 1
        hb = info.get("heartbeat") or {}
        lines = [
            f"# Watchdog incident {now.isoformat(timespec='seconds')}",
            "",
            "## Failing checks",
            *[f"- {item}" for item in failures],
            "",
            "## State",
            f"- loop pid: {info.get('pid') or 'none'} (alive={info.get('alive')})",
            f"- heartbeat: {json.dumps(hb, ensure_ascii=True) if hb else '(missing/unreadable)'}",
            f"- heartbeat age: {info.get('hb_age')}",
            f"- phase: {info.get('phase') or '-'}; task: {info.get('task') or '-'}",
            f"- rounds.jsonl lines: {info.get('rounds_lines')}; last: {info.get('last_round')}",
            f"- no-new-round for: {info.get('round_age', 0):.0f}s",
            f"- task check: {info.get('task_check')}",
            f"- merge state: {info.get('merge') or 'clean'}",
            f"- free disk: {info.get('disk_free', 0) / 1024 ** 3:.2f} GB",
            f"- consecutive failed checks: {self.fail_count}",
            f"- episode: auto_fix_done={self.episode_auto_fix_done} ai_attempts={self.episode_ai_attempts}",
            f"- caps: restarts/hour={self.restarts_last_hour()}/{self.max_restarts_per_hour} "
            f"model/hour={self.model_calls_last_hour()}/{self.max_model_calls_per_hour} "
            f"model/day={self.model_calls_last_day()}/{self.max_model_calls_per_day}",
            "",
            "## Git status",
            "```",
            self._git_text("status", "--short") or "(clean)",
            "```",
            "Recent commits:",
            "```",
            self._git_text("log", "--oneline", "-5") or "(none)",
            "```",
        ]
        task = str(info.get("task") or "-")
        if task and task != "-" and not task.startswith("improvement-"):
            task_path = self.root / "tasks" / f"{task}.md"
            if task_path.exists():
                try:
                    content = task_path.read_text(encoding="utf-8", errors="replace")
                except OSError:
                    content = ""
                lines += [
                    "",
                    f"## Current task file (tasks/{task}.md)",
                    "```markdown",
                    content[:8000] + ("\n... [truncated]" if len(content) > 8000 else ""),
                    "```",
                ]
        loop_lines = self._tail_lines(self.loop_log, 20)
        if not loop_lines:
            loop_lines = self._tail_lines(Path("/tmp/loop.out"), 20)
        lines += [
            "",
            "## Last 20 log lines (loop output)",
            "```",
            *(loop_lines or ["(no loop output captured yet)"]),
            "```",
            "",
            "## Last 10 watchdog log lines",
            "```",
            *(self._tail_lines(self.watchdog_log, 10) or ["(none)"]),
            "```",
            "",
        ]
        path.write_text("\n".join(lines), encoding="utf-8", newline="\n")
        self.log(f"EVENT kind=INCIDENT file={path.relative_to(self.root).as_posix()} checks={one_line('; '.join(failures), 300)}")
        return path

    def _restore_task_file(self, task: str) -> bool:
        if not task or task == "-" or task.startswith("improvement-"):
            return False
        pending = self.root / "tasks" / f"{task}.md"
        rel = f"tasks/{task}.md"
        shown = subprocess.run(
            ["git", "show", f"HEAD:{rel}"], cwd=self.root, capture_output=True,
            text=True, encoding="utf-8", errors="replace", timeout=20,
        )
        if shown.returncode == 0 and shown.stdout.strip():
            try:
                pending.parent.mkdir(parents=True, exist_ok=True)
                if pending.exists():
                    backup = self.incidents_dir / "backups" / f"{int(time.time())}-{task}.md.bak"
                    backup.parent.mkdir(parents=True, exist_ok=True)
                    shutil.copy2(pending, backup)
                pending.write_text(shown.stdout, encoding="utf-8", newline="\n")
                self.log(f"EVENT kind=AUTO_FIX action=reset_task_from_head path={rel}")
                return True
            except OSError as exc:
                self.log(f"EVENT kind=AUTO_FIX action=reset_task_from_head result=failed detail={one_line(exc, 200)}")
                return False
        if pending.exists():
            backup = self.incidents_dir / "backups" / f"{int(time.time())}-{task}.md.bak"
            try:
                backup.parent.mkdir(parents=True, exist_ok=True)
                shutil.move(str(pending), str(backup))
                self.log(f"EVENT kind=AUTO_FIX action=quarantine_untracked_task path={rel} backup={backup.name}")
                return True
            except OSError as exc:
                self.log(f"EVENT kind=AUTO_FIX action=quarantine_untracked_task result=failed detail={one_line(exc, 200)}")
        return False

    def try_auto_fix(self, failures: list[str], info: dict[str, Any]) -> bool:
        applied = False
        text = "\n".join(failures)

        if "task_file:" in text:
            if self._restore_task_file(str(info.get("task") or "-")):
                applied = True

        if self.lock_path.exists() and self._clear_stale_lock():
            self.log("EVENT kind=AUTO_FIX action=clear_stale_lock")
            applied = True

        needs_restart = False
        if "loop_process:" in text:
            needs_restart = True
        if "heartbeat:" in text or "rounds:" in text:
            needs_restart = True
        if needs_restart:
            if self.restart_loop("auto_fix_restart"):
                self.log("EVENT kind=AUTO_FIX action=restart_loop")
                applied = True
        return applied

    def _safe_rel_path(self, raw: str) -> str:
        normalized = str(raw or "").strip().replace("\\", "/")
        if not normalized or normalized.startswith("/") or ":" in normalized:
            raise ValueError("path must be relative")
        parts = [part for part in normalized.split("/") if part]
        if not parts or any(part in (".", "..") for part in parts):
            raise ValueError("path must not contain '.' or '..'")
        if parts[0] in (".git", "logs", ".github"):
            raise ValueError("path is not writable by the watchdog")
        rel = "/".join(parts)
        if not any(rel.startswith(prefix) for prefix in ALLOWED_AI_PREFIXES):
            raise ValueError("path must be under controller/, tasks/, or game/")
        target = (self.root / rel).resolve()
        root_resolved = self.root.resolve()
        if root_resolved not in target.parents:
            raise ValueError("path escapes repository")
        return rel

    def _apply_ai_changes(self, changes: list[dict[str, Any]], incident_path: Path) -> tuple[bool, str]:
        if not isinstance(changes, list) or not changes:
            return False, "model returned no changes"
        backup_dir = self.incidents_dir / "backups" / incident_path.stem
        applied: list[tuple[str, Path | None]] = []
        try:
            for change in changes[:12]:
                if not isinstance(change, dict):
                    raise ValueError("change is not an object")
                action = str(change.get("action", "")).strip().lower()
                rel = self._safe_rel_path(str(change.get("path", "")))
                target = self.root / rel
                backup: Path | None = None
                if target.exists():
                    backup_dir.mkdir(parents=True, exist_ok=True)
                    backup = backup_dir / rel.replace("/", "__")
                    if not backup.exists():
                        shutil.copy2(target, backup)
                if action == "write":
                    content = change.get("content")
                    if not isinstance(content, str):
                        raise ValueError(f"{rel}: write content must be a string")
                    if len(content) > MAX_AI_FILE_CHARS:
                        raise ValueError(f"{rel}: content too large")
                    target.parent.mkdir(parents=True, exist_ok=True)
                    target.write_text(content, encoding="utf-8", newline="\n")
                elif action == "edit":
                    if not target.exists():
                        raise ValueError(f"{rel}: edit target does not exist")
                    search = change.get("search")
                    replace = change.get("replace")
                    if not isinstance(search, str) or not isinstance(replace, str):
                        raise ValueError(f"{rel}: edit needs string search/replace")
                    old = target.read_text(encoding="utf-8")
                    if old.count(search) != 1:
                        raise ValueError(f"{rel}: edit search must match exactly once (found {old.count(search)})")
                    new = old.replace(search, replace, 1)
                    if new == old:
                        raise ValueError(f"{rel}: edit would not change the file")
                    target.write_text(new, encoding="utf-8", newline="\n")
                else:
                    raise ValueError(f"{rel}: unsupported action '{action}'")
                applied.append((rel, backup))
            if not applied:
                return False, "no changes applied"
            return True, f"applied {len(applied)} change(s): {', '.join(rel for rel, _ in applied)}"
        except (OSError, ValueError) as exc:
            for rel, backup in reversed(applied):
                target = self.root / rel
                try:
                    if backup is not None and backup.exists():
                        target.parent.mkdir(parents=True, exist_ok=True)
                        shutil.copy2(backup, target)
                    elif backup is None and target.exists():
                        target.unlink()
                except OSError:
                    pass
            return False, f"apply failed (rolled back): {one_line(exc, 300)}"

    def _call_writer_model(self, incident_path: Path) -> tuple[bool, str]:
        if not self.api_key:
            return False, "NVIDIA_API_KEY is not set"
        incident_text = incident_path.read_text(encoding="utf-8", errors="replace")[:MAX_INCIDENT_CHARS]
        system_prompt = (
            "You are the WRITER watchdog fixer for an automated Unity Android game build loop. "
            "The loop watchdog detected repeated failures, wrote this incident file, and its one automatic "
            "fix did not restore health. Propose the smallest safe fix that unblocks the loop.\n"
            "Return ONLY one JSON object, no markdown fences:\n"
            '{"summary":"short reason and fix","changes":['
            '{"action":"write","path":"game/... or tasks/... or controller/...","content":"full file content"},'
            '{"action":"edit","path":"...","search":"exact text appearing once","replace":"replacement text"}]}\n'
            "Rules: only paths under controller/, tasks/, or game/. Never edit .git, logs, .github, or secrets. "
            "Never delete files or git history. Keep the game original (no GTA/Rockstar/Free Fire), single-player, "
            "and buildable on Unity 2022.3. Prefer a tiny fix: restore/trim a broken task markdown file or correct "
            "a small bug. If nothing safe can be fixed from the incident, return empty changes."
        )
        body = {
            "model": self.writer_model,
            "messages": [
                {"role": "system", "content": system_prompt},
                {"role": "user", "content": f"INCIDENT FILE:\n{incident_text}"},
            ],
            "temperature": 0.2,
            "max_tokens": 16384,
            "stream": False,
        }
        request = urllib.request.Request(
            f"{self.base_url}/chat/completions",
            data=json.dumps(body).encode("utf-8"),
            headers={
                "Authorization": f"Bearer {self.api_key}",
                "Content-Type": "application/json",
                "Accept": "application/json",
            },
            method="POST",
        )
        try:
            with urllib.request.urlopen(request, timeout=self.api_timeout) as response:
                payload = json.loads(response.read().decode("utf-8", errors="replace"))
        except urllib.error.HTTPError as exc:
            return False, f"HTTP {exc.code} from model API"
        except (urllib.error.URLError, TimeoutError, OSError, ValueError) as exc:
            return False, f"model call failed: {one_line(exc, 200)}"
        try:
            content = payload["choices"][0]["message"]["content"]
            if isinstance(content, list):
                content = "".join(str(part.get("text", "")) for part in content if isinstance(part, dict))
            text = str(content).strip()
            if text.startswith("```"):
                text = re.sub(r"^```[a-zA-Z]*\s*", "", text)
                text = re.sub(r"\s*```$", "", text)
            start = text.find("{")
            end = text.rfind("}")
            if start == -1 or end <= start:
                return False, "model reply did not contain JSON"
            data = json.loads(text[start:end + 1])
        except (KeyError, IndexError, TypeError, ValueError, json.JSONDecodeError) as exc:
            return False, f"could not parse model reply: {one_line(exc, 200)}"
        summary = one_line(data.get("summary", "no summary"), 240)
        applied, detail = self._apply_ai_changes(data.get("changes", []), incident_path)
        return applied, f"{summary} | {detail}"

    def _escalate(self, failures: list[str], info: dict[str, Any]) -> None:
        incident_path = self.write_incident(failures, info)
        self.fail_count = 0
        self.pass_streak = 0
        self.episode_healthy_since = None

        if not self.episode_auto_fix_done:
            self.episode_auto_fix_done = True
            self.new_round_since_escalation = False
            fixed = self.try_auto_fix(failures, info)
            if fixed:
                self.log(
                    f"EVENT kind=AUTO_FIX result=applied incident={incident_path.name} "
                    f"checks={one_line('; '.join(failures), 200)}"
                )
                return
            self.log(f"EVENT kind=AUTO_FIX result=none incident={incident_path.name}")

        if self.episode_ai_attempts >= MAX_AI_FIX_ATTEMPTS_PER_EPISODE:
            self.stop_and_block(
                f"two AI-assisted fixes failed in a row; incident={incident_path.name}; "
                f"checks={one_line('; '.join(failures), 300)}"
            )
            return

        if (self.model_calls_last_hour() >= self.max_model_calls_per_hour
                or self.model_calls_last_day() >= self.max_model_calls_per_day):
            self.stop_and_block(
                f"watchdog model-call cap reached (hour={self.model_calls_last_hour()}/"
                f"{self.max_model_calls_per_hour}, day={self.model_calls_last_day()}/"
                f"{self.max_model_calls_per_day}); incident={incident_path.name}"
            )
            return

        self.episode_ai_attempts += 1
        self.new_round_since_escalation = False
        attempt = self.episode_ai_attempts
        self.log(f"EVENT kind=AI_CALL model={self.writer_model} attempt={attempt} incident={incident_path.name}")
        applied, detail = self._call_writer_model(incident_path)
        self.log(
            f"EVENT kind=AI_FIX attempt={attempt} result={'applied' if applied else 'failed'} "
            f"detail={one_line(detail, 300)} incident={incident_path.name}"
        )
        if not applied:
            # Still restart once so a transient API/model failure does not stop the loop immediately.
            self.restart_loop(f"ai_fix_failed_{attempt}")
        else:
            self.restart_loop(f"ai_fix_{attempt}")

    def _maybe_recover_episode(self) -> None:
        if not (self.episode_auto_fix_done or self.episode_ai_attempts):
            return
        now = time.monotonic()
        if self.episode_healthy_since is None:
            self.episode_healthy_since = now
        if (now - self.episode_healthy_since) >= RECOVERY_SECONDS:
            self.log(
                f"EVENT kind=RECOVERED how=healthy_window auto_fix_done={self.episode_auto_fix_done} "
                f"ai_attempts={self.episode_ai_attempts}"
            )
            self.episode_auto_fix_done = False
            self.episode_ai_attempts = 0
            self.episode_healthy_since = None

    def _handle_result(self, failures: list[str], info: dict[str, Any]) -> None:
        if failures:
            self.fail_count += 1
            self.pass_streak = 0
            self.episode_healthy_since = None
            self.log(
                f"CHECK fail count={self.fail_count} checks={one_line('; '.join(failures), 500)}"
            )
            if self.fail_count >= FAILURES_TO_ESCALATE and not self.blocked:
                self._escalate(failures, info)
            return
        self.fail_count = 0
        self.pass_streak += 1
        hb_age = info.get("hb_age")
        hb_text = f"{hb_age:.1f}s" if isinstance(hb_age, (int, float)) else "n/a"
        self.log(
            f"CHECK ok pid={info.get('pid')} hb_age={hb_text} rounds={info.get('rounds_lines')} "
            f"last={one_line(info.get('last_round'), 120)} phase={info.get('phase') or '-'} "
            f"task={info.get('task') or '-'} disk={info.get('disk_free', 0) / 1024 ** 3:.1f}GB"
        )
        self._maybe_recover_episode()

    # ---------- main loop ----------

    def _start(self) -> None:
        for directory in (self.logs_dir, self.incidents_dir, self.controller_dir):
            directory.mkdir(parents=True, exist_ok=True)
        lock_pid = self._read_lock_pid()
        if lock_pid is not None and pid_alive(lock_pid):
            self.external_pid = lock_pid
            self._started_once = True
            self.child_started_at = time.monotonic()
            self.log(f"EVENT kind=ADOPT pid={lock_pid} reason=existing_live_loop_lock")
            return
        self._clear_stale_lock()
        self.spawn_loop("initial")

    def run(self) -> int:
        self.log(f"WATCHDOG start pid={os.getpid()} root={self.root}")
        if self.stop_path.exists():
            self.log("STOP file present at startup; watchdog exits without starting the loop")
            return 0
        self._start()
        try:
            while not self.blocked:
                if self.stop_path.exists():
                    self.log("STOP file detected; stopping loop and exiting cleanly")
                    self.stop_loop("STOP", wait_for_stop_file=True)
                    return 0
                failures, info = self._check()
                if self.stop_path.exists():
                    continue
                self._handle_result(failures, info)
                if self.blocked:
                    break
                wake_at = time.monotonic() + self.check_interval
                while time.monotonic() < wake_at:
                    if self.stop_path.exists():
                        break
                    time.sleep(min(0.25, max(0.0, wake_at - time.monotonic())))
        except KeyboardInterrupt:
            self.log("watchdog interrupted; stopping loop")
            self.stop_loop("Interrupted")
            return 130
        except Exception as exc:  # never leave the loop running unmonitored
            self.log(f"watchdog crashed: {type(exc).__name__}: {one_line(exc, 300)}")
            self.stop_and_block(f"watchdog crash: {type(exc).__name__}: {one_line(exc, 300)}")
            return 1
        return 1 if self.blocked else 0


def main(argv: list[str] | None = None) -> int:
    parser = argparse.ArgumentParser(description="Watchdog for the Mobile RP build loop.")
    parser.add_argument("--root", default=None, help="Repository root (defaults to parent of controller/).")
    args = parser.parse_args(argv)
    root = Path(args.root).resolve() if args.root else Path(__file__).resolve().parents[1]
    watchdog = Watchdog(root)
    return watchdog.run()


if __name__ == "__main__":
    sys.exit(main())
