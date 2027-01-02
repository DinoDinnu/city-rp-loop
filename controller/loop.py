#!/usr/bin/env python3
"""Automated Writer/Reviewer loop for the Unity Android game in this repo.

Run:  python controller/loop.py
Stop: create a file named STOP in the repository root.
"""

from __future__ import annotations

import argparse
import base64
import difflib
import json
import mimetypes
import os
import re
import shutil
import subprocess
import sys
import threading
import time
import urllib.error
import urllib.request
from dataclasses import dataclass
from datetime import datetime, timezone
from pathlib import Path, PurePosixPath
from typing import Any, Callable

# Model IDs and base URL verified against NVIDIA docs / GET /v1/models.
# Writer switched from z-ai/glm-5.3-flash on 2026-12-31 because the hosted
# GLM endpoint hung with zero response bytes; Nemotron 3 Ultra is responsive.
WRITER_MODEL = "nvidia/nemotron-3-ultra-550b-a55b"
REVIEWER_MODEL = "nvidia/nemotron-3.5-super-vl-120b-a12b"
DEFAULT_BASE_URL = "https://integrate.api.nvidia.com/v1"

MAX_REQUESTS_PER_MINUTE = 30
WRITER_MAX_TOKENS = 32000
REVIEWER_MAX_TOKENS = 16384
MAX_REVIEW_ROUNDS = 6
MAX_PLAN_ROUNDS = 2
MAX_ROUND_FOLLOWUPS = 3
MAX_FOLLOWUPS_PER_TASK = 5
DEFAULT_MAX_RUNTIME_SECONDS = 11 * 60 * 60
DEFAULT_HEARTBEAT_SECONDS = 5 * 60
DEFAULT_BUILD_TIMEOUT_SECONDS = 6 * 60 * 60
DEFAULT_CODE_CHAR_BUDGET = 80_000
MAX_CHANGES_PER_ROUND = 12
MAX_SCREENSHOT_BYTES = 8 * 1024 * 1024
API_TIMEOUT_SECONDS = 600
API_429_MAX_RETRIES = 5

IGNORED_GAME_DIRS = {
    "Library", "Temp", "Obj", "Logs", "UserSettings", "Build", "Builds",
    "MemoryCaptures", "Recordings",
}
TEXT_EXTENSIONS = {
    ".cs", ".json", ".asmdef", ".shader", ".compute", ".cginc", ".hlsl",
    ".txt", ".md", ".yaml", ".yml", ".xml", ".uss", ".uxml", ".csv",
    ".ini", ".props", ".targets", ".asset",
}
SCREENSHOT_EXTENSIONS = {".png", ".jpg", ".jpeg", ".webp"}


def utc_now() -> str:
    return datetime.now(timezone.utc).isoformat(timespec="seconds")


def process_alive(pid: int) -> bool:
    """Return True when a process with this PID exists (best effort, cross-platform)."""
    if not isinstance(pid, int) or pid <= 0:
        return False
    if os.name == "nt":
        try:
            import ctypes
            kernel32 = ctypes.windll.kernel32
            handle = kernel32.OpenProcess(0x1000, False, pid)  # PROCESS_QUERY_LIMITED_INFORMATION
            if not handle:
                return False
            try:
                code = ctypes.c_ulong()
                if not kernel32.GetExitCodeProcess(handle, ctypes.byref(code)):
                    return False
                return code.value == 259  # STILL_ACTIVE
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


def fmt_duration(seconds: float) -> str:
    total = max(0, int(seconds))
    hours, rem = divmod(total, 3600)
    minutes, secs = divmod(rem, 60)
    return f"{hours:02d}:{minutes:02d}:{secs:02d}"


def one_line(text: Any, limit: int = 300) -> str:
    value = re.sub(r"\s+", " ", str(text or "")).strip()
    return value if len(value) <= limit else value[: limit - 3].rstrip() + "..."


class LoopStop(Exception):
    """Base for clean loop shutdown."""


class StopRequested(LoopStop):
    pass


class TimeLimitReached(LoopStop):
    pass


class BlockedError(Exception):
    """Three strikes (or an unrecoverable gate failure)."""


class LoopError(Exception):
    """Fatal configuration or repository problem."""


class ModelNotFoundError(LoopError):
    pass


class NvidiaAPIError(Exception):
    pass


class RateLimitExhausted(NvidiaAPIError):
    pass


class ModelOutputError(Exception):
    pass


class ChangeError(Exception):
    pass


@dataclass
class Config:
    root: Path
    base_url: str = DEFAULT_BASE_URL
    max_requests_per_minute: int = MAX_REQUESTS_PER_MINUTE
    max_runtime_seconds: int = DEFAULT_MAX_RUNTIME_SECONDS
    heartbeat_seconds: float = DEFAULT_HEARTBEAT_SECONDS
    build_timeout_seconds: int = DEFAULT_BUILD_TIMEOUT_SECONDS
    build_poll_seconds: float = 20.0
    code_char_budget: int = DEFAULT_CODE_CHAR_BUDGET
    api_timeout_seconds: float = API_TIMEOUT_SECONDS

    @classmethod
    def from_env(cls, root: Path) -> "Config":
        return cls(
            root=root,
            base_url=os.environ.get("NVIDIA_BASE_URL", DEFAULT_BASE_URL).rstrip("/"),
            max_requests_per_minute=int(os.environ.get("LOOP_MAX_REQUESTS_PER_MINUTE", str(MAX_REQUESTS_PER_MINUTE))),
            max_runtime_seconds=int(os.environ.get("LOOP_MAX_RUNTIME_SECONDS", DEFAULT_MAX_RUNTIME_SECONDS)),
            heartbeat_seconds=float(os.environ.get("LOOP_HEARTBEAT_SECONDS", DEFAULT_HEARTBEAT_SECONDS)),
            build_timeout_seconds=int(os.environ.get("LOOP_BUILD_TIMEOUT_SECONDS", DEFAULT_BUILD_TIMEOUT_SECONDS)),
            build_poll_seconds=float(os.environ.get("LOOP_BUILD_POLL_SECONDS", "20")),
            code_char_budget=int(os.environ.get("LOOP_CODE_CHAR_BUDGET", DEFAULT_CODE_CHAR_BUDGET)),
            api_timeout_seconds=float(os.environ.get("LOOP_API_TIMEOUT_SECONDS", API_TIMEOUT_SECONDS)),
        )

    @property
    def rate_interval_seconds(self) -> float:
        # +0.1s safety margin so sleep jitter never pushes us past 30 requests/minute.
        return 60.0 / float(self.max_requests_per_minute) + 0.1


class Deadline:
    def __init__(self, seconds: float):
        self.seconds = float(seconds)
        self.start = time.monotonic()
        self.end = self.start + self.seconds

    def elapsed(self) -> float:
        return time.monotonic() - self.start

    def remaining(self) -> float:
        return self.end - time.monotonic()

    def check(self) -> None:
        if self.remaining() <= 0:
            raise TimeLimitReached(f"session runtime limit reached ({fmt_duration(self.seconds)})")

    def sleep(self, seconds: float) -> None:
        if seconds <= 0:
            self.check()
            return
        self.check()
        time.sleep(min(seconds, max(0.0, self.remaining())))
        self.check()


class Control:
    """STOP-file and runtime checks shared by every phase."""

    def __init__(self, root: Path, deadline: Deadline):
        self.root = root
        self.stop_file = root / "STOP"
        self.deadline = deadline
        self.phase = "startup"
        self.task = "-"

    def set(self, phase: str, task: str = "-") -> None:
        self.phase = phase
        self.task = task

    def stop_requested(self) -> bool:
        return self.stop_file.exists()

    def check(self) -> None:
        if self.stop_requested():
            raise StopRequested("STOP file found")
        self.deadline.check()


class RateLimiter:
    """Global pacing across both models: at most max_requests_per_minute starts."""

    def __init__(self, min_interval_seconds: float, deadline: Deadline):
        self.min_interval = float(min_interval_seconds)
        self.deadline = deadline
        self._lock = threading.Lock()
        self._last_start: float | None = None
        self.call_starts: list[float] = []

    def wait(self) -> None:
        with self._lock:
            now = time.monotonic()
            if self._last_start is not None:
                delay = self._last_start + self.min_interval - now
                if delay > 0:
                    self.deadline.sleep(delay)
            start = time.monotonic()
            self._last_start = start
            self.call_starts.append(start)


class NvidiaClient:
    """Minimal OpenAI-compatible client for NVIDIA's hosted NIM endpoints."""

    def __init__(self, config: Config, api_key: str, limiter: RateLimiter, deadline: Deadline):
        self.config = config
        self._api_key = api_key
        self.limiter = limiter
        self.deadline = deadline
        self.base_url = config.base_url
        self.last_finish_reason: str | None = None
        self.last_content_chars = 0

    def _request(self, method: str, path: str, payload: dict[str, Any] | None = None) -> dict[str, Any]:
        url = f"{self.base_url}{path}"
        body = json.dumps(payload).encode("utf-8") if payload is not None else None
        for retry in range(API_429_MAX_RETRIES + 1):
            self.limiter.wait()
            self.deadline.check()
            timeout = max(1.0, min(self.config.api_timeout_seconds, self.deadline.remaining()))
            headers = {"Authorization": f"Bearer {self._api_key}", "Accept": "application/json"}
            if body is not None:
                headers["Content-Type"] = "application/json"
            request = urllib.request.Request(url, data=body, headers=headers, method=method)
            try:
                raw = self._fetch_with_wall_timeout(request, timeout)
                parsed = json.loads(raw)
                if not isinstance(parsed, dict):
                    raise NvidiaAPIError("API returned a non-object JSON response")
                return parsed
            except urllib.error.HTTPError as exc:
                detail = one_line(exc.read().decode("utf-8", errors="replace"), 240)
                if exc.code == 429:
                    if retry >= API_429_MAX_RETRIES:
                        raise RateLimitExhausted(
                            f"HTTP 429 persisted after {API_429_MAX_RETRIES} retries"
                        ) from None
                    delay = float(2 ** (retry + 1))
                    retry_after = (exc.headers.get("Retry-After") or "").strip()
                    if retry_after.isdigit():
                        delay = max(delay, float(retry_after))
                    print(f"HTTP 429: backing off {delay:.0f}s (retry {retry + 1}/{API_429_MAX_RETRIES})", flush=True)
                    self.deadline.sleep(delay)
                    continue
                raise NvidiaAPIError(f"{method} {path} failed: HTTP {exc.code} {detail}") from None
            except (urllib.error.URLError, TimeoutError, OSError, json.JSONDecodeError) as exc:
                raise NvidiaAPIError(f"{method} {path} failed: {type(exc).__name__}: {one_line(exc, 200)}") from None
        raise RateLimitExhausted("HTTP 429 retry loop exhausted")

    @staticmethod
    def _fetch_with_wall_timeout(request: urllib.request.Request, timeout: float) -> str:
        """Enforce a total wall-clock timeout even if the server trickles bytes."""
        result: dict[str, Any] = {}

        def worker() -> None:
            try:
                with urllib.request.urlopen(request, timeout=timeout) as response:
                    result["raw"] = response.read().decode("utf-8", errors="replace")
            except BaseException as exc:  # propagated to the caller thread
                result["error"] = exc

        thread = threading.Thread(target=worker, daemon=True)
        thread.start()
        thread.join(timeout)
        if thread.is_alive():
            raise TimeoutError(f"request exceeded {timeout:.0f}s wall-clock timeout")
        if "error" in result:
            raise result["error"]
        return str(result.get("raw", ""))

    def validate_models(self) -> None:
        data = self._request("GET", "/models")
        ids = {item.get("id") for item in data.get("data", []) if isinstance(item, dict)}
        missing = [model for model in (WRITER_MODEL, REVIEWER_MODEL) if model not in ids]
        if missing:
            raise ModelNotFoundError(f"NVIDIA model ID(s) not available: {', '.join(missing)}")

    def chat(
        self,
        model: str,
        messages: list[dict[str, Any]],
        max_tokens: int,
        reasoning_effort: str | None = None,
    ) -> str:
        payload: dict[str, Any] = {
            "model": model,
            "messages": messages,
            "temperature": 0.2,
            "max_tokens": max_tokens,
            "stream": False,
        }
        if reasoning_effort:
            payload["reasoning_effort"] = reasoning_effort
        prompt_chars = sum(len(str(m.get("content", ""))) for m in messages)
        started = time.monotonic()
        print(f"API START model={model} max_tokens={max_tokens} prompt_chars={prompt_chars}", flush=True)
        try:
            data = self._request("POST", "/chat/completions", payload)
        except Exception as exc:
            print(
                f"API FAIL model={model} after {time.monotonic() - started:.0f}s: "
                f"{type(exc).__name__}: {one_line(exc, 180)}",
                flush=True,
            )
            raise
        print(f"API OK model={model} in {time.monotonic() - started:.0f}s", flush=True)
        try:
            choice = data["choices"][0]
            content = choice["message"]["content"]
            finish_reason = choice.get("finish_reason")
        except (KeyError, IndexError, TypeError):
            raise NvidiaAPIError("completion response did not contain choices[0].message.content") from None
        if isinstance(content, list):
            content = "".join(part.get("text", "") for part in content if isinstance(part, dict))
        self.last_finish_reason = str(finish_reason) if finish_reason is not None else None
        self.last_content_chars = len(content) if isinstance(content, str) else 0
        if not isinstance(content, str) or not content.strip():
            raise NvidiaAPIError(f"completion returned empty content (finish_reason={finish_reason})")
        return content


class ErrorTracker:
    """Stops after the same error category occurs 3 times in a row."""

    def __init__(self, limit: int = 3):
        self.limit = limit
        self.last_category: str | None = None
        self.count = 0

    def record(self, category: str, detail: str = "") -> bool:
        if category == self.last_category:
            self.count += 1
        else:
            self.last_category = category
            self.count = 1
        return self.count >= self.limit

    def reset(self) -> None:
        self.last_category = None
        self.count = 0


class RoundLogger:
    def __init__(self, logs_dir: Path):
        self.logs_dir = logs_dir
        self.logs_dir.mkdir(parents=True, exist_ok=True)
        self.path = logs_dir / "rounds.jsonl"

    def log(
        self,
        task: str,
        phase: str,
        round_no: int,
        model: str,
        summary: str,
        decision: str,
        size_impact: str,
    ) -> None:
        entry = {
            "time": utc_now(),
            "task": task,
            "phase": phase,
            "round": round_no,
            "model": model,
            "summary": one_line(summary, 400),
            "decision": decision,
            "estimated_size_impact": one_line(size_impact, 200),
        }
        with self.path.open("a", encoding="utf-8", newline="\n") as handle:
            handle.write(json.dumps(entry, ensure_ascii=True) + "\n")
        print(
            f"ROUND task={task} phase={phase} round={round_no} "
            f"decision={decision} models={one_line(model, 90)}",
            flush=True,
        )


class Heartbeat(threading.Thread):
    """Writes controller/heartbeat.txt every 15s and prints a console heartbeat.

    The watchdog reads heartbeat.txt to prove the loop process is alive and
    making progress; a separate, frequent file write keeps that check accurate
    even when the console heartbeat interval is set to 5 minutes.
    """

    FILE_INTERVAL_SECONDS = 15.0

    def __init__(self, interval: float, deadline: Deadline, control: Control, root: Path | None = None):
        super().__init__(name="heartbeat", daemon=True)
        self.interval = max(0.1, float(interval))
        self.deadline = deadline
        self.control = control
        self.root = root
        self.path = (root / "controller" / "heartbeat.txt") if root is not None else None
        self._stop_event = threading.Event()

    def write_file(self) -> None:
        if self.path is None:
            return
        payload = {
            "time": utc_now(),
            "epoch": round(time.time(), 3),
            "pid": os.getpid(),
            "phase": self.control.phase,
            "task": self.control.task,
            "elapsed_seconds": round(self.deadline.elapsed(), 1),
            "remaining_seconds": round(max(0.0, self.deadline.remaining()), 1),
        }
        try:
            self.path.parent.mkdir(parents=True, exist_ok=True)
            tmp = self.path.with_suffix(".txt.tmp")
            tmp.write_text(json.dumps(payload, ensure_ascii=True) + "\n", encoding="utf-8", newline="\n")
            os.replace(tmp, self.path)
        except OSError:
            pass

    def run(self) -> None:
        self.write_file()
        now = time.monotonic()
        next_print = now + self.interval
        next_file = now + self.FILE_INTERVAL_SECONDS
        slice_seconds = max(0.05, min(1.0, self.interval, self.FILE_INTERVAL_SECONDS))
        while not self._stop_event.wait(slice_seconds):
            now = time.monotonic()
            if now >= next_file:
                self.write_file()
                next_file = now + self.FILE_INTERVAL_SECONDS
            if now >= next_print:
                print(
                    f"HEARTBEAT {utc_now()} elapsed={fmt_duration(self.deadline.elapsed())} "
                    f"remaining={fmt_duration(self.deadline.remaining())} "
                    f"phase={self.control.phase} task={self.control.task}",
                    flush=True,
                )
                next_print = now + self.interval

    def stop(self) -> None:
        self._stop_event.set()
        self.write_file()


def _repair_unescaped_quotes(raw: str) -> str:
    """Escape raw double quotes that appear inside JSON string values.

    Models writing C# often emit e.g. `$"NPC_{i}"` without escaping the inner
    quotes. A quote only closes a JSON string when the next non-space character
    is a JSON delimiter; otherwise it is content and gets a backslash.
    """
    out: list[str] = []
    in_string = False
    index = 0
    length = len(raw)
    while index < length:
        char = raw[index]
        if in_string and char == "\\" and index + 1 < length:
            out.append(char)
            out.append(raw[index + 1])
            index += 2
            continue
        if char == '"':
            if not in_string:
                in_string = True
                out.append(char)
                index += 1
                continue
            lookahead = index + 1
            while lookahead < length and raw[lookahead] in " \t\r\n":
                lookahead += 1
            next_char = raw[lookahead] if lookahead < length else ""
            if next_char in ",}]:":
                in_string = False
                out.append(char)
            else:
                out.append('\\"')
            index += 1
            continue
        out.append(char)
        index += 1
    return "".join(out)


def parse_json_object(text: str) -> dict[str, Any]:
    stripped = (text or "").strip()
    if stripped.startswith("```"):
        stripped = re.sub(r"^```[a-zA-Z0-9_-]*\s*", "", stripped)
        stripped = re.sub(r"\s*```$", "", stripped)
    candidates = [stripped]
    first, last = stripped.find("{"), stripped.rfind("}")
    if first != -1 and last > first:
        candidates.append(stripped[first : last + 1])
    for candidate in candidates:
        try:
            # strict=False tolerates raw newlines/tabs inside JSON strings,
            # which models often emit inside multi-line source code.
            value = json.loads(candidate, strict=False)
        except json.JSONDecodeError:
            continue
        if isinstance(value, dict):
            return value
    # Some replies prepend/append commentary around a valid JSON object.
    decoder = json.JSONDecoder(strict=False)
    for index, char in enumerate(stripped):
        if char != "{":
            continue
        try:
            value, _ = decoder.raw_decode(stripped, index)
        except json.JSONDecodeError:
            continue
        if isinstance(value, dict):
            return value
    # Last resort: repair unescaped quotes inside source-code strings.
    for candidate in candidates:
        fixed = _repair_unescaped_quotes(candidate)
        if fixed == candidate:
            continue
        try:
            value = json.loads(fixed, strict=False)
        except json.JSONDecodeError:
            continue
        if isinstance(value, dict):
            return value
    raise ModelOutputError("reply was not a valid JSON object")


def _required_text(obj: dict[str, Any], key: str, label: str, allow_empty: bool = False) -> str:
    value = obj.get(key)
    if not isinstance(value, str) or (not allow_empty and not value.strip()):
        raise ModelOutputError(f"{label}.{key} must be a non-empty string")
    return value.strip()


def validate_writer_schema(obj: dict[str, Any]) -> dict[str, Any]:
    if not isinstance(obj, dict):
        raise ModelOutputError("writer reply must be a JSON object")
    changes = obj.get("changes")
    # Some replies return one change object directly, or put a single change
    # object under "changes"; normalize both into the expected list.
    if changes is None and obj.get("action") in ("write", "edit"):
        changes = [obj]
    elif isinstance(changes, dict):
        changes = [changes]
    if not isinstance(changes, list) or not changes:
        raise ModelOutputError("writer.changes must be a non-empty list")
    if len(changes) > MAX_CHANGES_PER_ROUND:
        raise ModelOutputError(f"writer.changes exceeds {MAX_CHANGES_PER_ROUND} files for one small round")
    normalized = []
    for index, change in enumerate(changes):
        label = f"changes[{index}]"
        if not isinstance(change, dict):
            raise ModelOutputError(f"{label} must be an object")
        action = change.get("action")
        if action not in ("write", "edit"):
            raise ModelOutputError(f"{label}.action must be 'write' or 'edit'")
        path = _required_text(change, "path", label)
        if action == "write":
            content = change.get("content")
            if not isinstance(content, str):
                raise ModelOutputError(f"{label}.content must be a string")
            normalized.append({"action": "write", "path": path, "content": content})
        else:
            search = change.get("search")
            replace = change.get("replace")
            if not isinstance(search, str) or not search:
                raise ModelOutputError(f"{label}.search must be a non-empty string")
            if not isinstance(replace, str):
                raise ModelOutputError(f"{label}.replace must be a string")
            normalized.append({"action": "edit", "path": path, "search": search, "replace": replace})
    # The change set itself is fully validated above. Some models omit the
    # metadata fields even when the changes are valid, so derive safe fallbacks
    # instead of blocking the loop for three rounds over summary text.
    raw_summary = obj.get("summary")
    summary = raw_summary.strip() if isinstance(raw_summary, str) else ""
    if not summary:
        names = [Path(change["path"]).name for change in normalized[:3]]
        summary = f"Update {', '.join(names)}"
        if len(normalized) > 3:
            summary += f" (+{len(normalized) - 3} more)"
    raw_size = obj.get("size_impact")
    size_impact = raw_size.strip() if isinstance(raw_size, str) else ""
    if not size_impact:
        changed_lines = 0
        for change in normalized:
            text = change.get("content", change.get("replace", ""))
            changed_lines += text.count("\n") + (1 if text else 0)
        size_impact = f"{len(normalized)} file(s), ~{changed_lines} lines"
    return {"summary": summary, "size_impact": size_impact, "changes": normalized}


def validate_tasks_schema(obj: dict[str, Any], minimum: int = 1, maximum: int = 80) -> list[dict[str, Any]]:
    if not isinstance(obj, dict) or not isinstance(obj.get("tasks"), list):
        raise ModelOutputError("expected JSON object with a 'tasks' list")
    raw_tasks = obj["tasks"]
    if not (minimum <= len(raw_tasks) <= maximum):
        raise ModelOutputError(f"tasks must contain between {minimum} and {maximum} entries")
    tasks: list[dict[str, Any]] = []
    for index, raw in enumerate(raw_tasks):
        label = f"tasks[{index}]"
        if not isinstance(raw, dict):
            raise ModelOutputError(f"{label} must be an object")
        title = _required_text(raw, "title", label)
        files = raw.get("files_likely_to_change")
        if not isinstance(files, list) or not files:
            raise ModelOutputError(f"{label}.files_likely_to_change must be a non-empty list")
        clean_files = []
        for item in files:
            if not isinstance(item, str) or not item.strip():
                raise ModelOutputError(f"{label}.files_likely_to_change entries must be strings")
            clean_files.append(item.strip())
        tasks.append({
            "title": title[:100],
            "goal": _required_text(raw, "goal", label),
            "acceptance_test": _required_text(raw, "acceptance_test", label),
            "size_performance_limit": _required_text(raw, "size_performance_limit", label),
            "files_likely_to_change": clean_files,
        })
    return tasks


def validate_review_schema(obj: dict[str, Any]) -> dict[str, Any]:
    if not isinstance(obj, dict):
        raise ModelOutputError("reviewer reply must be a JSON object")
    decision = _required_text(obj, "decision", "reviewer").upper()
    if decision not in ("APPROVED", "CHANGES_REQUESTED"):
        raise ModelOutputError("reviewer.decision must be APPROVED or CHANGES_REQUESTED")
    summary = _required_text(obj, "summary", "reviewer")
    critique = obj.get("critique", "")
    if not isinstance(critique, str):
        raise ModelOutputError("reviewer.critique must be a string")
    if decision == "CHANGES_REQUESTED" and not critique.strip():
        raise ModelOutputError("reviewer.critique is required when changes are requested")
    size_estimate = obj.get("size_estimate", "not estimated")
    if not isinstance(size_estimate, str):
        size_estimate = "not estimated"
    followups = obj.get("follow_up_requests", [])
    if not isinstance(followups, list):
        raise ModelOutputError("reviewer.follow_up_requests must be a list")
    clean_followups = [one_line(item, 300) for item in followups if isinstance(item, str) and item.strip()]
    return {
        "decision": decision,
        "summary": summary,
        "critique": critique.strip(),
        "size_estimate": one_line(size_estimate, 200),
        "follow_up_requests": clean_followups[:MAX_ROUND_FOLLOWUPS],
    }


def validate_plan_review_schema(obj: dict[str, Any]) -> dict[str, Any]:
    if not isinstance(obj, dict):
        raise ModelOutputError("plan reviewer reply must be a JSON object")
    approved = obj.get("approved")
    if not isinstance(approved, bool):
        raise ModelOutputError("plan reviewer.approved must be true or false")
    summary = _required_text(obj, "summary", "plan reviewer")
    issues = obj.get("issues", [])
    if not isinstance(issues, list):
        raise ModelOutputError("plan reviewer.issues must be a list")
    clean_issues = [one_line(item, 500) for item in issues if isinstance(item, str) and item.strip()]
    return {"approved": approved, "summary": summary, "issues": clean_issues}


def slugify(text: str) -> str:
    slug = re.sub(r"[^a-z0-9]+", "-", text.lower()).strip("-")
    return (slug[:48].rstrip("-")) or "task"


def task_file_text(number: int, task: dict[str, Any]) -> str:
    files = "\n".join(f"- `{path}`" for path in task["files_likely_to_change"])
    return (
        f"# {number:03d} - {task['title']}\n\n"
        f"## Goal\n{task['goal']}\n\n"
        f"## Acceptance Test\n{task['acceptance_test']}\n\n"
        f"## Size / Performance Limit\n{task['size_performance_limit']}\n\n"
        f"## Files Likely to Change\n{files}\n"
    )


def parse_task_file(path: Path) -> dict[str, Any]:
    text = path.read_text(encoding="utf-8")
    first_line = next((line for line in text.splitlines() if line.startswith("# ")), path.stem)
    heading = first_line[2:].strip()
    title = re.sub(r"^\d+\s*[-:]\s*", "", heading).strip() or path.stem
    files: list[str] = []
    in_files = False
    for line in text.splitlines():
        if line.startswith("## "):
            in_files = "files" in line.lower()
            continue
        if in_files:
            match = re.search(r"`([^`]+)`", line)
            if match:
                files.append(match.group(1).strip())
            elif line.strip().startswith("- "):
                files.append(line.strip()[2:].strip())
    return {"id": path.stem, "title": title, "text": text, "files": files, "path": path}


def next_task_number(tasks_dir: Path, done_dir: Path) -> int:
    highest = 0
    for directory in (tasks_dir, done_dir):
        if not directory.exists():
            continue
        for path in directory.glob("*.md"):
            match = re.match(r"^(\d+)", path.name)
            if match:
                highest = max(highest, int(match.group(1)))
    return highest + 1


WRITER_RULES = """Hard rules:
- Everything must be original. Never use GTA, Rockstar, or Free Fire names, characters, logos, maps, music, dialogue, or assets.
- Single-player only. Do not implement multiplayer, voice/text chat, or networking. The only multiplayer item allowed is a menu button that increments a vote counter.
- Never write API keys, tokens, or secrets in code. Read secrets from environment variables only.
- Make ONE small change per round. Change at most 12 files. Code must be valid Unity C# and stay inside the task's size/performance limits.
- Never rewrite a whole existing file unless it is under 100 lines. Check CURRENT CODE: if an existing file has 100+ lines, use "edit" with a unique search/replace instead of "write".
- Only touch paths under game/. Never touch .github, controller, logs, tasks, secrets, or files outside game/.
- Ads are image-only Google AdMob with a visible close X from the first frame, calm moments only, max one per session, and the game paused while shown. No video ads."""

WRITER_JSON_SHAPE = """Return ONLY one JSON object, no markdown fences, using exactly this shape:
{"summary":"short description","size_impact":"e.g. +1 file, ~80 lines; or +12 KB texture","changes":[
 {"action":"write","path":"game/...","content":"full file content"},
 {"action":"edit","path":"game/...","search":"exact text that appears once","replace":"replacement text"}
]}
Use "write" only for a new file or an existing file under 100 lines. Use "edit" for targeted changes to larger files. Never return empty changes."""

WRITER_SYSTEM = f"""You are the WRITER model in an automated build loop for an original Unity Android roleplay-life game (Unity URP, C#).
Follow GAME_BRIEF.md and the current task exactly.
{WRITER_RULES}
{WRITER_JSON_SHAPE}"""

REVIEWER_SYSTEM = """You are the REVIEWER model (vision-language) in an automated build loop for an original Unity Android roleplay-life game.
Review the WRITER's diff for the current task against GAME_BRIEF.md, the task goal, acceptance test, and size/performance limits.
Check:
1. Does the diff advance the task goal and acceptance test?
2. Is it correct and compile-plausible for Unity/C# (missing references, bad APIs, broken scenes, placeholder logic for required behavior)?
3. Does it respect the task and brief limits (30 FPS on cheap Android, 1.5 GB memory, base under 200 MB, chunk streaming, pooling, at most 30 full-AI NPCs, staggered updates, etc. where relevant)?
4. Is it one small change, with no unrelated rewrite of a file that had 100+ lines before this round and no whole-project churn?
5. Original IP only (no GTA/Rockstar/Free Fire names, characters, logos, maps, music, or assets), no secrets/keys, and no multiplayer/chat/networking implementation (the vote button and its counter only).
6. Ads remain image-only AdMob, visible close X from the first frame, calm moments only, max one per session, game paused while shown.
7. If a screenshot is attached, inspect it for visible UI/visual problems relevant to the task and report concrete issues. If no screenshot is attached, do not invent one.
Approve when this increment is acceptable even if later tasks remain. Do not demand out-of-scope features. Request changes only for real, concrete problems the Writer can fix in the next round.
Return ONLY JSON, no markdown fences:
{"decision":"APPROVED" or "CHANGES_REQUESTED","summary":"short reason","critique":"concrete actionable fixes; empty string when APPROVED","size_estimate":"estimated diff size / asset impact","follow_up_requests":["optional concrete follow-ups: bugs, size cuts, polish; max 3; [] if none"]}
Only populate follow_up_requests when approving. Never request multiplayer or copied IP."""

PLANNER_SYSTEM = """You are the WRITER-PLANNER in an automated build loop for an original Unity Android roleplay-life game.
Turn GAME_BRIEF.md into a compact ordered task list: one markdown task per feature, in the brief's PLAYER SYSTEMS priority order and REALITY RULES.
Requirements:
- Use the game name from GAME_BRIEF.md (NAME line) when present; otherwise choose a short original name. Never use GTA, Rockstar, Free Fire, or any existing game.
- Respect REALITY RULES: first task bootstraps the Unity URP project and Android build settings, then plan the smallest playable vertical slice as early as its prerequisites allow (one district, 10 NPCs with speech, one job, one car, settings menu, clip button) with measured performance, memory, APK size and a screenshot harness, then expand district by district.
- Follow the PLAYER SYSTEMS priority order 1-16 when sequencing tasks. Prerequisite foundation tasks (bootstrap, UI framework, tests/screenshot harness, settings menu, clip button) may come earlier for the vertical slice, but no later feature may jump ahead of an earlier priority system without a stated prerequisite.
- One feature per task, each achievable in one small Writer round (at most 12 files, focused). Split large features into smaller tasks; never create oversized tasks.
- Cover every brief area: offline-first original Indian-style city (autos, chai stalls, markets, flyovers, local shops, festivals, cricket); multilingual UI/NPC lines (English, Hindi, Telugu first); cheap-phone targets (2-4 GB RAM), 30 FPS, Low (default)/Medium presets, base under 200 MB, Play Asset Delivery packs, log size impact of every change; districts (downtown, residential, bazaar/market, industrial docks, beach, highway ring, outskirts); procedural map tool; real roads, traffic lights, sidewalks, crossings, alleys, parking; interiors; day/night and weather; chunk streaming with additive scenes/Addressables, async loading, configurable radius, far skyline, memory within 1.5 GB; graphics detail only where player looks (nearby streets, player vehicle, NPC faces in talk, shop fronts), low-poly, low-res textures, atlases, instancing, LOD, occlusion culling, fog, URP mobile profile, ASTC; NPC data (name, age, job, home, workplace, personality, needs, mood, schedule, short-term memory, relationship value), full sim max 30 near player, far schedule simulation, utility AI + behavior trees, all listed actions, pooling, staggered updates; NPC voice and reactions for bumps/pushes/hits/close driving/honks/steals/help/greets/ignores depending on personality/mood/relationship/language, voice profiles (pitch/speed/tone/style), original clips or Android TTS researched with docs and size impact logged, content setting Casual (default) and Family-friendly with no slurs/hate/sexual content and no cloned real voices, player voice option, voice options screen (global style, speech/subtitles toggles, subtitle size, per-language voice); audio settings (separate master/music/effects/NPC voices/vehicle/ambient/UI sliders, mute toggles, mono/stereo, battery saver audio, save settings); custom HUD editor (drag, resize, rotate, opacity, Classic/Minimal/Left-hand/Right-hand/Large buttons layouts, toggles for minimap/health/hunger/energy/money/wanted level, reset, save up to 3 presets); controls (sensitivity, camera distance, tilt/steering style, auto-run, helpers) and accessibility (text size, color-blind options, haptics); recording and sharing (clip last N seconds or start/stop, phone gallery vertical-friendly, quality/duration/mic/game audio/watermark options, permissions only when used, research lightest Android screen-capture approach and log battery/size/performance cost), share sheet for Instagram/YouTube Shorts/WhatsApp, photo mode (hide HUD, free camera, filters, save/share), highlight markers offering Save clip? at a calm moment; ghost players offline export/import city profile code or file (job, home, reputation, outfit), friend codes, no live servers; live events seasonal festival/sports packs such as Diwali and cricket with downloadable packs and offline fallback; all PLAYER SYSTEMS 1-16 (movement/camera/touch/vehicle enter-exit; chunk streaming + procedural map; settings menu; character creation with name/look/backstory/voice; vehicles with traffic and lights; NPC citizens with brains, schedules, memory; NPC speech/reactions/voice profiles/subtitles; jobs taxi, mechanic, delivery, shopkeeper, paramedic, police as roleplay loops; home with apartment, money, hunger, energy, health; crime and consequences wanted level, police, fines, jail/hospital, reputation; relationships and memory; clip recording, photo mode, share; ghost player import/export; save/load; ads and Vote for multiplayer counter button; festival event pack system); monetisation (free to play, image-only AdMob ads, no video, visible X from first frame, calm moments only, max one per session, pause game while ad shows, Google Play policy, Android App Bundle).
- Do NOT plan the LATER item: no real-time multiplayer, voice/text chat, or networking implementation. Only the "Vote for multiplayer" button and counter.
- Use compact wording. Use as many tasks as needed, usually 45-65, never more than 80.
Each task object must contain: title, goal, acceptance_test, size_performance_limit, files_likely_to_change (list under game/).
Acceptance tests must include: build passes, tests pass, screenshot checked, frame time, memory and APK size logged (for bootstrap, use CI build + editor tests + screenshot harness). Size/performance limits must cite concrete budgets from the brief (30 FPS, 1.5 GB memory, base under 200 MB, max 30 full-AI NPCs, <=12 files).
Return ONLY JSON, no markdown fences: {"tasks":[{"title":"...","goal":"...","acceptance_test":"...","size_performance_limit":"...","files_likely_to_change":["game/..."]}]}"""

PLAN_REVIEWER_SYSTEM = """You are the REVIEWER checking a proposed task list against GAME_BRIEF.md.
Find missing steps, wrong order, or oversized tasks.
Checks:
- Priority order matches PLAYER SYSTEMS 1-16 and REALITY RULES: Unity/CI bootstrap first, a small playable vertical slice early (one district, 10 NPCs with speech, one job, one car, settings menu, clip button) proven with performance/memory/APK size/screenshots, then district-by-district expansion. Prerequisite foundation tasks may precede slice items, but later features must not jump ahead of earlier priority systems without a stated dependency.
- Every brief area is covered once, without duplicates: Indian-style city features and English/Hindi/Telugu languages; cheap-phone targets, Low/Medium presets, base under 200 MB, Play Asset Delivery, 1.5 GB memory; districts, procedural map, roads/traffic lights/sidewalks/crossings/alleys, interiors, day/night/weather; chunk streaming with Addressables additive scenes, async loading, configurable radius, far skyline; detail-where-player-looks graphics, low-poly, atlases, instancing, LOD, occlusion, fog, URP mobile, ASTC; NPC data/schedules/memory, max 30 full-AI near player, far schedule simulation, utility AI + behavior trees, listed actions, pooling, staggered updates; NPC reaction triggers, voice profiles, original clips or Android TTS with research and size impact, Casual/Family-friendly content rules, player voice, voice options screen, subtitles, per-language voice; audio sliders/mute/mono-stereo/battery saver/save; HUD editor (drag/resize/rotate/opacity/layouts/toggles/reset/3 presets), controls and accessibility; clip recording options and lightest Android approach research/logged cost, share sheet, photo mode, highlight markers at calm moments; ghost player offline code/file import-export with friend codes and no servers; seasonal live event packs (Diwali, cricket) with offline fallback; all PLAYER SYSTEMS 1-16; image-only AdMob rules (visible X from first frame, calm moments, max one per session, paused game, no video, AAB).
- No LATER item: never plan real-time multiplayer, voice/text chat, or networking; only the "Vote for multiplayer" button and counter.
- One feature per task, and each task fits one small Writer round (<=12 files). If a task is oversized, list its number/title and exactly how to split it.
- Every task has goal, acceptance test (build passes, tests pass, screenshot checked, frame time, memory and APK size logged), size/performance limit with concrete budgets, and files likely to change.
- No GTA/Rockstar/Free Fire names or assets, original IP only, ads policy covered.
Approve only when there are no blocking issues. Return ONLY JSON, no markdown fences:
{"approved":true or false,"summary":"short reason","issues":["specific actionable fix, or empty list"]}"""

FOLLOWUP_SYSTEM = f"""You are the WRITER converting REVIEWER follow-up requests into small task files for an original Unity Android game.
{WRITER_RULES}
Rules: create 1-3 follow-up task objects total when requests are non-empty (never more than 3; global cap is 5 new tasks per finished task). Only create tasks for concrete bugs, size cuts, or polish the Reviewer requested. Do not duplicate existing pending tasks. Each task needs title, goal, acceptance_test, size_performance_limit, files_likely_to_change. No multiplayer implementation.
Return ONLY JSON, no markdown fences: {{"tasks":[{{"title":"...","goal":"...","acceptance_test":"...","size_performance_limit":"...","files_likely_to_change":["game/..."]}}]}}"""

IMPROVEMENT_SYSTEM = f"""You are the WRITER in an improvement pass for an original Unity Android game. All planned tasks are done. Find the largest assets and scripts and make one small change that reduces build/download size or improves runtime performance without breaking features, the acceptance tests, or budgets.
Priorities: remove or compress unused/oversized assets, lower import sizes via editor scripts/settings, enable texture/audio/mesh compression, atlases, LODs, occlusion, pooling, instancing, staggered AI updates, shorter draw distance/fog, or simplify heavy code. Report the expected size/performance effect in size_impact. If a previous attempt failed its build, do not repeat it.
{WRITER_RULES}
{WRITER_JSON_SHAPE}"""


def read_brief(root: Path) -> str:
    path = root / "GAME_BRIEF.md"
    if not path.exists():
        raise LoopError("GAME_BRIEF.md is missing from the repository root")
    return path.read_text(encoding="utf-8")


def _is_ignored_game_rel(rel: str) -> bool:
    parts = PurePosixPath(rel).parts
    return any(part in IGNORED_GAME_DIRS for part in parts)


def _list_game_files(root: Path) -> list[tuple[str, Path, int]]:
    game = root / "game"
    if not game.exists():
        return []
    files: list[tuple[str, Path, int]] = []
    for path in game.rglob("*"):
        if not path.is_file():
            continue
        rel = path.relative_to(root).as_posix()
        if _is_ignored_game_rel(rel) or path.name == ".DS_Store":
            continue
        try:
            size = path.stat().st_size
        except OSError:
            continue
        files.append((rel, path, size))
    return files


def _read_text_limited(path: Path, max_chars: int) -> str | None:
    try:
        data = path.read_bytes()
    except OSError:
        return None
    if b"\x00" in data[:4096]:
        return None
    try:
        text = data.decode("utf-8")
    except UnicodeDecodeError:
        return None
    if len(text) > max_chars:
        return text[:max_chars].rstrip() + "\n... [truncated]"
    return text


def collect_code_context(root: Path, focus_paths: list[str], budget_chars: int) -> str:
    entries = _list_game_files(root)
    if not entries:
        return "(No files exist under game/ yet.)"
    lines = [f"FILES UNDER game/ ({len(entries)} files):"]
    for rel, _, size in sorted(entries)[:220]:
        lines.append(f"- {rel} ({size} bytes)")
    if len(entries) > 220:
        lines.append(f"- ... {len(entries) - 220} more files omitted from the map")
    text = "\n".join(lines) + "\n\nCURRENT CODE (focus files first, then source/config files, truncated to fit):\n"
    remaining = max(4_000, budget_chars - len(text))

    focus: list[str] = []
    for raw in focus_paths:
        rel = raw.strip().strip("`").replace("\\", "/")
        if rel.startswith("game/") and rel not in focus and not _is_ignored_game_rel(rel):
            focus.append(rel)
    by_rel = {rel: (path, size) for rel, path, size in entries}
    ordered: list[tuple[str, bool]] = []
    for rel in focus:
        if rel in by_rel:
            ordered.append((rel, True))
    rest = []
    for rel, path, _ in entries:
        suffix = path.suffix.lower()
        if suffix in TEXT_EXTENSIONS or path.name in ("Dockerfile", "Makefile"):
            rest.append((rel, path))
    rest.sort(key=lambda item: (0 if item[1].suffix.lower() == ".cs" else 1, item[0]))
    for rel, _ in rest:
        if rel not in focus:
            ordered.append((rel, False))

    included = 0
    omitted = 0
    for rel, is_focus in ordered:
        path, size = by_rel[rel]
        if remaining < 400:
            omitted += 1
            continue
        cap = min(remaining, 30_000 if is_focus else 12_000)
        content = _read_text_limited(path, cap)
        if content is None:
            omitted += 1
            continue
        header = f"\n--- FILE: {rel} ({size} bytes) ---\n"
        chunk = header + content
        if not chunk.endswith("\n"):
            chunk += "\n"
        text += chunk
        remaining -= len(chunk)
        included += 1
    if omitted:
        text += f"\n... {omitted} text/config files omitted or truncated by the context budget.\n"
    return text[: max(4_000, budget_chars)]


def largest_inventory(root: Path) -> str:
    entries = _list_game_files(root)
    assets = [(rel, path, size) for rel, path, size in entries if path.suffix.lower() != ".cs"]
    scripts = [(rel, path, size) for rel, path, size in entries if path.suffix.lower() == ".cs"]
    assets.sort(key=lambda item: (-item[2], item[0]))
    scripts.sort(key=lambda item: (-item[2], item[0]))
    lines = [f"LARGEST ASSETS (top {min(12, len(assets))} of {len(assets)} non-script files):"]
    if not assets:
        lines.append("- none yet")
    for rel, _, size in assets[:12]:
        lines.append(f"- {rel}: {size} bytes ({size / 1024:.1f} KB)")
    lines.append("")
    lines.append(f"LARGEST SCRIPTS (top {min(10, len(scripts))} of {len(scripts)} .cs files):")
    if not scripts:
        lines.append("- none yet")
    for rel, path, size in scripts[:10]:
        try:
            line_count = len(path.read_text(encoding="utf-8", errors="replace").splitlines())
        except OSError:
            line_count = 0
        lines.append(f"- {rel}: {size} bytes, {line_count} lines")
    return "\n".join(lines)


class Loop:
    def __init__(
        self,
        config: Config,
        client: Any,
        deadline: Deadline,
        build_verifier: Callable[[str], tuple[str, str]] | None = None,
        heartbeat_interval: float | None = None,
    ):
        self.config = config
        self.root = config.root
        self.client = client
        self.deadline = deadline
        self.tasks_dir = self.root / "tasks"
        self.done_dir = self.tasks_dir / "done"
        self.logs_dir = self.root / "logs"
        self.game_dir = self.root / "game"
        self.control = Control(self.root, deadline)
        self.errors = ErrorTracker(limit=3)
        self.logger = RoundLogger(self.logs_dir)
        self.baseline: dict[str, str | None] = {}
        self.touched: set[str] = set()
        self.pending_untracked: set[str] = set()
        self.failed_improvements: list[str] = []
        self.build_verifier = build_verifier
        interval = config.heartbeat_seconds if heartbeat_interval is None else heartbeat_interval
        self.heartbeat = Heartbeat(interval, deadline, self.control, root=self.root)
        self.lock_path = self.root / "controller" / "loop.lock"
        self._lock_owned = False

    # ---------- process lock / heartbeat coordination with the watchdog ----------

    def _read_running_lock_pid(self) -> int | None:
        try:
            data = json.loads(self.lock_path.read_text(encoding="utf-8"))
            pid = int(data.get("pid", 0))
        except (OSError, ValueError, TypeError, json.JSONDecodeError):
            return None
        if pid > 0 and pid != os.getpid() and process_alive(pid):
            return pid
        return None

    def _acquire_lock(self) -> None:
        self.lock_path.parent.mkdir(parents=True, exist_ok=True)
        other = self._read_running_lock_pid()
        if other is not None:
            raise LoopError(f"another loop process is already running (pid {other})")
        payload = {"pid": os.getpid(), "started": utc_now()}
        tmp = self.lock_path.with_suffix(".lock.tmp")
        tmp.write_text(json.dumps(payload, ensure_ascii=True) + "\n", encoding="utf-8", newline="\n")
        os.replace(tmp, self.lock_path)
        self._lock_owned = True

    def _release_lock(self) -> None:
        if not self._lock_owned:
            return
        try:
            data = json.loads(self.lock_path.read_text(encoding="utf-8"))
            if int(data.get("pid", 0)) == os.getpid():
                self.lock_path.unlink(missing_ok=True)
        except (OSError, ValueError, TypeError, json.JSONDecodeError):
            pass
        self._lock_owned = False

    # ---------- git / repository plumbing ----------

    def _git(self, *args: str, check: bool = True) -> subprocess.CompletedProcess[str]:
        completed = subprocess.run(
            ["git", *args],
            cwd=self.root,
            text=True,
            encoding="utf-8",
            errors="replace",
            capture_output=True,
            timeout=600,
        )
        if check and completed.returncode != 0:
            detail = one_line(completed.stderr or completed.stdout, 400)
            raise LoopError(f"git {' '.join(args[:2])} failed: {detail}")
        return completed

    def _git_retry(self, args: list[str], category: str, deadline_aware: bool = True) -> subprocess.CompletedProcess[str]:
        for attempt in range(1, 4):
            completed = self._git(*args, check=False)
            if completed.returncode == 0:
                self.errors.reset()
                return completed
            detail = one_line(completed.stderr or completed.stdout, 400)
            if self.errors.record(category, detail):
                raise BlockedError(f"3 consecutive {category} errors: {detail}")
            if attempt == 3:
                raise BlockedError(f"{category} failed 3 times: {detail}")
            delay = min(2 ** attempt, 10)
            if deadline_aware:
                self.deadline.sleep(delay)
            else:
                time.sleep(min(delay, 3))
        raise BlockedError(f"{category} failed")

    def _preflight(self) -> None:
        if not self.root.exists():
            raise LoopError(f"repository root does not exist: {self.root}")
        for directory in (self.tasks_dir, self.done_dir, self.logs_dir, self.game_dir):
            directory.mkdir(parents=True, exist_ok=True)
        inside = self._git("rev-parse", "--is-inside-work-tree", check=False)
        if inside.returncode != 0 or inside.stdout.strip() != "true":
            raise LoopError("not a git repository; run this from the repository root checkout")
        branch = self._git("rev-parse", "--abbrev-ref", "HEAD", check=False).stdout.strip()
        if branch != "main":
            raise LoopError(f"current branch is '{branch}', but the build workflow and loop require 'main'")
        remote = self._git("remote", "get-url", "origin", check=False)
        if remote.returncode != 0:
            raise LoopError("git remote 'origin' is not configured")
        status = self._git("status", "--porcelain", check=False).stdout.strip()
        if status:
            sample = "; ".join(status.splitlines()[:5])
            raise LoopError(f"working tree is not clean before start: {sample}")

    def _clear_pending(self) -> None:
        self.baseline.clear()
        self.touched.clear()
        self.pending_untracked.clear()

    def _abort_uncommitted(self) -> None:
        """Undo only files touched by this loop since the last commit."""
        for rel in sorted(self.touched):
            exists_in_head = self._git("cat-file", "-e", f"HEAD:{rel}", check=False).returncode == 0
            if exists_in_head:
                self._git("checkout", "HEAD", "--", rel, check=False)
            else:
                target = self.root / rel
                try:
                    target.unlink(missing_ok=True)
                except OSError:
                    pass
        for rel in sorted(self.pending_untracked):
            target = self.root / rel
            try:
                target.unlink(missing_ok=True)
            except OSError:
                pass
        self._clear_pending()

    def _write_blocked(self, reason: str) -> None:
        self.logs_dir.mkdir(parents=True, exist_ok=True)
        path = self.logs_dir / "blocked.txt"
        with path.open("a", encoding="utf-8", newline="\n") as handle:
            handle.write(f"[{utc_now()}] phase={self.control.phase} task={self.control.task}\n")
            handle.write(one_line(reason, 1200) + "\n\n")

    def _commit_push(self, subject: str, body: str) -> str:
        self._git_retry(["add", "-A"], "git:add")
        staged = self._git("diff", "--cached", "--quiet", check=False)
        if staged.returncode == 0:
            raise BlockedError("nothing staged to commit")
        self._git_retry(["commit", "-m", subject, "-m", body], "git:commit")
        # The commit now owns the change; clear pending before push so a blocked
        # push cannot make the tree dirty by deleting committed new files.
        self._clear_pending()
        for attempt in range(1, 4):
            pushed = self._git("push", "origin", "HEAD:main", check=False)
            if pushed.returncode == 0:
                self.errors.reset()
                return self._git("rev-parse", "HEAD").stdout.strip()
            detail = one_line(pushed.stderr or pushed.stdout, 400)
            if attempt == 3:
                self._record_failure("git:push", detail)
                raise BlockedError(f"git:push failed 3 times: {detail}")
            # Remote moved ahead (e.g. an external fix was pushed): rebase and retry.
            fetched = self._git("fetch", "origin", "main", check=False)
            if fetched.returncode == 0:
                rebased = self._git("rebase", "origin/main", check=False)
                if rebased.returncode != 0:
                    self._git("rebase", "--abort", check=False)
                    self._record_failure("git:push", detail)
                    raise BlockedError(f"git:push failed and rebase conflicted: {detail}")
            time.sleep(min(2 ** attempt, 10))
        raise BlockedError("git:push failed")

    # ---------- top-level lifecycle ----------

    def _record_failure(self, category: str, detail: str) -> None:
        if self.errors.record(category, detail):
            raise BlockedError(f"3 consecutive errors in {category}: {one_line(detail, 300)}")

    def run(self) -> int:
        code = 0
        try:
            self._acquire_lock()
        except LoopError as exc:
            print(f"LOOP ERROR: {one_line(exc, 500)}", flush=True)
            return 1
        self.heartbeat.start()
        try:
            self._preflight()
            pending = list(self.tasks_dir.glob("*.md"))
            already_done = list(self.done_dir.glob("*.md"))
            if not pending and not already_done:
                self._planning_pass()
            self._task_loop()
        except StopRequested:
            self._abort_uncommitted()
            print("STOP file detected. Exiting cleanly.", flush=True)
        except TimeLimitReached as exc:
            self._abort_uncommitted()
            print(f"RUNTIME LIMIT REACHED: {exc}. Exiting cleanly.", flush=True)
        except BlockedError as exc:
            self._abort_uncommitted()
            self._write_blocked(str(exc))
            print(f"BLOCKED: {one_line(exc, 500)}", flush=True)
            code = 1
        except LoopError as exc:
            self._abort_uncommitted()
            print(f"LOOP ERROR: {one_line(exc, 500)}", flush=True)
            code = 1
        except KeyboardInterrupt:
            self._abort_uncommitted()
            print("Interrupted. Uncommitted loop changes were reverted.", flush=True)
            code = 130
        except Exception as exc:  # never leave silent partial state
            self._abort_uncommitted()
            reason = f"unexpected {type(exc).__name__}: {one_line(exc, 500)}"
            self._write_blocked(reason)
            print(f"BLOCKED: {reason}", flush=True)
            code = 1
        finally:
            self.heartbeat.stop()
            self.heartbeat.join(timeout=1.0)
            self._release_lock()
        return code

    def _task_loop(self) -> None:
        improvement_number = 0
        while True:
            self.control.check()
            pending = sorted(self.tasks_dir.glob("*.md"))
            if pending:
                self._run_task(pending[0])
                continue
            improvement_number += 1
            self._run_improvement(improvement_number)

    # ---------- model call helper ----------

    def _ask_json(
        self,
        label: str,
        model: str,
        messages: list[dict[str, Any]],
        validator: Callable[[dict[str, Any]], Any],
        max_tokens: int,
    ) -> Any:
        last_error = ""
        for attempt in range(1, 4):
            self.control.check()
            outgoing = list(messages)
            if last_error:
                outgoing.append({
                    "role": "user",
                    "content": (
                        f"Your previous reply for {label} was rejected ({last_error}). "
                        "Return ONLY the required valid JSON. Do not add markdown fences or commentary."
                    ),
                })
            try:
                # GLM-5.3-Flash cannot disable reasoning and reasoning tokens count toward max_tokens.
                effort = "low" if model == "z-ai/glm-5.3-flash" else None
                text = self.client.chat(model, outgoing, max_tokens=max_tokens, reasoning_effort=effort)
            except RateLimitExhausted as exc:
                raise BlockedError(str(exc)) from None
            except NvidiaAPIError as exc:
                detail = one_line(exc, 300)
                self._record_failure(f"{label}:api", detail)
                last_error = f"API error: {detail}"
                if attempt == 3:
                    raise BlockedError(f"{label} failed after 3 API attempts: {detail}") from None
                self.deadline.sleep(min(2 ** attempt, 10))
                continue
            parsed: dict[str, Any] | None = None
            try:
                parsed = parse_json_object(text)
                result = validator(parsed)
            except (ModelOutputError, ValueError, KeyError, TypeError) as exc:
                detail = one_line(exc, 250)
                finish = self.client.last_finish_reason or "unknown"
                chars = self.client.last_content_chars
                keys = sorted(parsed.keys())[:10] if isinstance(parsed, dict) else []
                diagnostic = f"{detail} [finish_reason={finish}, chars={chars}, keys={keys}]"
                print(f"INVALID {label} attempt {attempt}: {diagnostic}", flush=True)
                self._record_failure(f"{label}:output", detail)
                last_error = f"invalid output: {diagnostic}"
                if attempt == 3:
                    raise BlockedError(
                        f"{label} produced invalid output 3 times: {detail} "
                        f"(finish_reason={finish}, chars={chars}, keys={keys})"
                    ) from None
                continue
            self.errors.reset()
            return result
        raise BlockedError(f"{label} failed after 3 attempts")

    # ---------- planning ----------

    @staticmethod
    def _tasks_for_prompt(tasks: list[dict[str, Any]]) -> str:
        blocks = []
        for index, task in enumerate(tasks, start=1):
            files = ", ".join(task["files_likely_to_change"])
            blocks.append(
                f"{index:03d}. {task['title']}\n"
                f"Goal: {task['goal']}\n"
                f"Acceptance test: {task['acceptance_test']}\n"
                f"Size/performance limit: {task['size_performance_limit']}\n"
                f"Files likely to change: {files}"
            )
        return "\n\n".join(blocks)

    def _write_task_files(
        self, tasks: list[dict[str, Any]], start_number: int | None = None
    ) -> list[Path]:
        start = start_number if start_number is not None else next_task_number(self.tasks_dir, self.done_dir)
        written: list[Path] = []
        for offset, task in enumerate(tasks):
            number = start + offset
            name = f"{number:03d}-{slugify(task['title'])}.md"
            target = self.tasks_dir / name
            suffix = 2
            while target.exists():
                target = self.tasks_dir / f"{number:03d}-task-{suffix}.md"
                suffix += 1
            target.write_text(task_file_text(number, task), encoding="utf-8", newline="\n")
            self.pending_untracked.add(target.relative_to(self.root).as_posix())
            written.append(target)
        return written

    def _planning_pass(self) -> None:
        self.control.set("planning", "planning")
        brief = read_brief(self.root)
        tasks: list[dict[str, Any]] | None = None
        feedback = ""
        for round_no in range(1, MAX_PLAN_ROUNDS + 1):
            self.control.check()
            if tasks is None:
                request = (
                    f"GAME_BRIEF:\n{brief}\n\n"
                    "Create the ordered task list for this game now. Return only the JSON object."
                )
            else:
                issues = feedback or "Improve coverage, ordering, and task sizing."
                request = (
                    f"GAME_BRIEF:\n{brief}\n\nYOUR PREVIOUS TASK LIST:\n{self._tasks_for_prompt(tasks)}\n\n"
                    f"REVIEWER ISSUES TO FIX:\n{issues}\n\n"
                    "Return the complete revised ordered task list as JSON. Split oversized tasks."
                )
            tasks = self._ask_json(
                "planner",
                WRITER_MODEL,
                [{"role": "system", "content": PLANNER_SYSTEM}, {"role": "user", "content": request}],
                lambda obj: validate_tasks_schema(obj, minimum=5, maximum=80),
                max_tokens=16384,
            )
            self.control.check()
            review_request = (
                f"GAME_BRIEF:\n{brief}\n\nPROPOSED TASK LIST:\n{self._tasks_for_prompt(tasks)}\n\n"
                "Review the task list now. Return only the JSON object."
            )
            review = self._ask_json(
                "plan_reviewer",
                REVIEWER_MODEL,
                [{"role": "system", "content": PLAN_REVIEWER_SYSTEM}, {"role": "user", "content": review_request}],
                validate_plan_review_schema,
                max_tokens=REVIEWER_MAX_TOKENS,
            )
            final_round = round_no == MAX_PLAN_ROUNDS
            if review["approved"]:
                decision = "PLAN_APPROVED"
            elif final_round:
                decision = "PLAN_ACCEPTED_AFTER_CAP"
            else:
                decision = "PLAN_REVISE"
            self.logger.log(
                "planning",
                "planning",
                round_no,
                f"{WRITER_MODEL} + {REVIEWER_MODEL}",
                f"{review['summary']} Issues: {'; '.join(review['issues']) or 'none'}",
                decision,
                f"{len(tasks)} task files, ~{sum(len(json.dumps(t)) for t in tasks)} JSON chars",
            )
            if review["approved"] or final_round:
                break
            feedback = "\n".join(f"- {issue}" for issue in (review["issues"] or [review["summary"]]))
        assert tasks is not None
        self.control.check()
        written = self._write_task_files(tasks)
        print(f"PLANNING WROTE {len(written)} TASKS ({written[0].name} .. {written[-1].name})", flush=True)
        self.control.check()
        sha = self._commit_push(
            "chore(tasks): create initial task plan",
            f"{len(written)} task files in priority order, produced by Writer with Reviewer planning checks.",
        )
        print(f"PLANNING DONE commit={sha[:10]}", flush=True)


    # ---------- writer file changes ----------

    def _safe_game_rel(self, raw_path: str) -> str:
        normalized = raw_path.strip().replace("\\", "/")
        pure = PurePosixPath(normalized)
        if pure.is_absolute() or not pure.parts or pure.parts[0] != "game":
            raise ChangeError("path must be relative and start with game/")
        if any(part in ("", ".", "..") for part in pure.parts):
            raise ChangeError("path must not contain '.', '..', or empty segments")
        if any(part in IGNORED_GAME_DIRS for part in pure.parts):
            raise ChangeError("path points inside a Unity generated/build folder")
        if len(pure.parts) < 2 or any(":" in part for part in pure.parts):
            raise ChangeError("path must name a file under game/")
        rel = pure.as_posix()
        game_root = self.game_dir.resolve()
        target = (self.root / rel).resolve()
        if game_root not in target.parents:
            raise ChangeError("path escapes game/")
        return rel

    def _apply_changes(self, changes: list[dict[str, Any]]) -> list[str]:
        before: dict[str, str | None] = {}
        state: dict[str, str | None] = {}
        order: list[str] = []

        def current(rel: str) -> str | None:
            if rel not in state:
                target = self.root / rel
                state[rel] = target.read_text(encoding="utf-8") if target.exists() else None
            return state[rel]

        for change in changes:
            rel = self._safe_game_rel(change["path"])
            old = current(rel)
            if change["action"] == "write":
                new = change["content"]
                if old is not None and new != old and len(old.splitlines()) >= 100:
                    # Allow compact in-place rewrites when most of the file is unchanged;
                    # reject wholesale rewrites of large files (those must use edit).
                    old_lines = old.splitlines()
                    new_lines = new.splitlines()
                    matcher = difflib.SequenceMatcher(None, old_lines, new_lines)
                    same_ratio = matcher.ratio()
                    if same_ratio < 0.5:
                        raise ChangeError(
                            f"{rel} has {len(old_lines)} lines; rewriting a 100+ line file is forbidden, "
                            f"use edit (only {same_ratio:.0%} of lines match)"
                        )
                if old == new:
                    raise ChangeError(f"{rel}: write would not change the file")
            else:
                if old is None:
                    raise ChangeError(f"{rel}: edit target does not exist")
                search, replace = change["search"], change["replace"]
                matches = old.count(search)
                if matches == 0:
                    # Tolerate trailing-whitespace drift by matching right-stripped lines once.
                    old_lines = old.splitlines()
                    search_lines = search.splitlines()
                    if search_lines:
                        wanted = [line.rstrip() for line in search_lines]
                        found: int | None = None
                        unique = True
                        for i in range(0, len(old_lines) - len(search_lines) + 1):
                            if [line.rstrip() for line in old_lines[i:i + len(search_lines)]] == wanted:
                                if found is not None:
                                    unique = False
                                    break
                                found = i
                        if found is not None and unique:
                            suffix = "\n" if search.endswith("\n") else ""
                            search = "\n".join(old_lines[found:found + len(search_lines)]) + suffix
                            matches = old.count(search)
                            if matches == 1 and replace.endswith("\n") and not suffix:
                                replace = replace[:-1]
                if matches != 1:
                    raise ChangeError(f"{rel}: edit search must match exactly once, found {matches}")
                new = old.replace(search, replace, 1)
                if new == old:
                    raise ChangeError(f"{rel}: edit would not change the file")
            if rel not in before:
                before[rel] = old
            state[rel] = new
            order.append(rel)

        changed = [(rel, before[rel], state[rel]) for rel in dict.fromkeys(order) if before[rel] != state[rel]]
        if not changed:
            raise ChangeError("change set produces no effective file changes")
        for rel, old, new in changed:
            if rel not in self.baseline:
                self.baseline[rel] = old
            target = self.root / rel
            target.parent.mkdir(parents=True, exist_ok=True)
            target.write_text(new or "", encoding="utf-8", newline="\n")
            self.touched.add(rel)
        return [rel for rel, _, _ in changed]

    def _build_diff(self) -> str:
        chunks: list[str] = []
        for rel in sorted(self.baseline):
            target = self.root / rel
            after = target.read_text(encoding="utf-8") if target.exists() else ""
            before = self.baseline[rel]
            old_lines = [line + "\n" for line in (before or "").splitlines()]
            new_lines = [line + "\n" for line in after.splitlines()]
            if old_lines == new_lines:
                continue
            diff = list(difflib.unified_diff(
                old_lines,
                new_lines,
                fromfile="/dev/null" if before is None else f"a/{rel}",
                tofile=f"b/{rel}",
                n=3,
            ))
            if diff:
                chunks.append("".join(diff))
        return "".join(chunks)

    def _latest_screenshot(self) -> Path | None:
        folder = self.game_dir / "Screenshots"
        if not folder.exists():
            return None
        images = [
            path for path in folder.rglob("*")
            if path.is_file() and path.suffix.lower() in SCREENSHOT_EXTENSIONS
        ]
        if not images:
            return None
        return max(images, key=lambda path: path.stat().st_mtime)

    # ---------- writer / reviewer prompts for code rounds ----------

    def _call_writer_and_apply(self, label: str, system_prompt: str, user_text: str) -> dict[str, Any]:
        base_messages = [
            {"role": "system", "content": system_prompt},
            {"role": "user", "content": user_text},
        ]
        last_error = ""
        for attempt in range(1, 4):
            self.control.check()
            messages = list(base_messages)
            if last_error:
                messages.append({
                    "role": "user",
                    "content": (
                        f"Your previous change set was rejected: {last_error}. "
                        "Return a corrected JSON change set only. Keep it small and under game/. "
                        "If it was cut off, make file contents compact (under 250 lines total) and close every JSON string and bracket."
                    ),
                })
            data = self._ask_json(label, WRITER_MODEL, messages, validate_writer_schema, max_tokens=WRITER_MAX_TOKENS)
            try:
                self._apply_changes(data["changes"])
            except ChangeError as exc:
                detail = one_line(exc, 300)
                self._record_failure(f"{label}:apply", detail)
                last_error = detail
                if attempt == 3:
                    raise BlockedError(f"{label} change set could not be applied 3 times: {detail}") from None
                continue
            return data
        raise BlockedError(f"{label} failed after 3 attempts")

    def _writer_round(
        self, task: dict[str, Any], critique: str | None, round_no: int, final_fix: bool
    ) -> dict[str, Any]:
        brief = read_brief(self.root)
        context = collect_code_context(self.root, task.get("files", []), self.config.code_char_budget)
        parts = [
            f"GAME_BRIEF:\n{brief}",
            f"CURRENT TASK ({task['id']}):\n{task['text']}",
            context,
            f"REVIEW ROUND: {round_no} of {MAX_REVIEW_ROUNDS}.",
        ]
        if critique:
            parts.append(f"REVIEWER CRITIQUE TO FIX (highest priority):\n{critique}")
        if final_fix:
            parts.append(
                "The 6-round review cap was reached. This is the single mandatory fix: "
                "apply the reviewer's last critique once, keep it small, and do not rewrite the project."
            )
        elif not critique:
            parts.append(
                "Make one small, focused change that advances this task and keeps the Unity project buildable. "
                "Return only the JSON change set."
            )
        else:
            parts.append("Fix the reviewer's critique with one small change and return only the JSON change set.")
        return self._call_writer_and_apply("writer", WRITER_SYSTEM, "\n\n".join(parts))

    def _reviewer_round(
        self,
        task: dict[str, Any],
        writer: dict[str, Any],
        diff: str,
        round_no: int,
        previous_critique: str | None,
    ) -> dict[str, Any]:
        brief = read_brief(self.root)
        shot = self._latest_screenshot()
        shot_note = "No screenshot found under game/Screenshots; review the diff only."
        image_part: dict[str, Any] | None = None
        if shot is not None:
            rel_shot = shot.relative_to(self.root).as_posix()
            size = shot.stat().st_size
            if size <= MAX_SCREENSHOT_BYTES:
                mime = mimetypes.guess_type(shot.name)[0] or "image/png"
                encoded = base64.b64encode(shot.read_bytes()).decode("ascii")
                image_part = {"type": "image_url", "image_url": {"url": f"data:{mime};base64,{encoded}"}}
                shot_note = f"Latest screenshot attached: {rel_shot} ({size} bytes). Inspect it for visible problems."
            else:
                shot_note = (
                    f"Latest screenshot {rel_shot} is {size} bytes, above the {MAX_SCREENSHOT_BYTES} byte "
                    "attachment limit; it was not attached. Review the diff only."
                )
        shown_diff = diff if len(diff) <= 60_000 else diff[:60_000] + "\n... [diff truncated]"
        text = "\n\n".join([
            f"GAME_BRIEF:\n{brief}",
            f"CURRENT TASK ({task['id']}):\n{task['text']}",
            f"REVIEW ROUND: {round_no} of {MAX_REVIEW_ROUNDS}",
            f"WRITER SUMMARY: {writer['summary']}\nWRITER SIZE IMPACT: {writer['size_impact']}",
            f"PREVIOUS CRITIQUE (verify it is fixed):\n{previous_critique or 'none'}",
            f"DIFF:\n```diff\n{shown_diff or '(empty diff)'}\n```",
            f"SCREENSHOT:\n{shot_note}",
            "Return only the JSON review object.",
        ])
        content: Any = text
        if image_part is not None:
            content = [{"type": "text", "text": text}, image_part]
        messages = [
            {"role": "system", "content": REVIEWER_SYSTEM},
            {"role": "user", "content": content},
        ]
        return self._ask_json("reviewer", REVIEWER_MODEL, messages, validate_review_schema, max_tokens=REVIEWER_MAX_TOKENS)

    # ---------- task execution ----------

    def _add_followups(self, task: dict[str, Any], requests: list[str], approval_summary: str) -> None:
        if not requests:
            return
        wanted = requests[: min(MAX_ROUND_FOLLOWUPS, MAX_FOLLOWUPS_PER_TASK)]
        brief = read_brief(self.root)
        pending_titles = []
        for path in sorted(self.tasks_dir.glob("*.md")):
            pending_titles.append(parse_task_file(path)["title"])
        user_text = (
            f"GAME_BRIEF:\n{brief}\n\n"
            f"FINISHED TASK:\n{task['text']}\n\n"
            f"REVIEWER APPROVAL SUMMARY:\n{approval_summary}\n\n"
            f"REVIEWER FOLLOW-UP REQUESTS (create 1-{len(wanted)} tasks, max {len(wanted)}):\n"
            + "\n".join(f"- {item}" for item in wanted)
            + "\n\nPENDING TASKS ALREADY QUEUED (do not duplicate):\n"
            + ("\n".join(f"- {title}" for title in pending_titles) or "- none")
            + "\n\nReturn only the JSON task list."
        )
        tasks = self._ask_json(
            "followup_planner",
            WRITER_MODEL,
            [{"role": "system", "content": FOLLOWUP_SYSTEM}, {"role": "user", "content": user_text}],
            lambda obj: validate_tasks_schema(obj, minimum=1, maximum=min(len(wanted), MAX_FOLLOWUPS_PER_TASK)),
            max_tokens=8192,
        )
        tasks = tasks[: min(MAX_FOLLOWUPS_PER_TASK, len(wanted), 3)]
        start = next_task_number(self.tasks_dir, self.done_dir)
        written = self._write_task_files(tasks, start)
        self.logger.log(
            task["id"],
            "followup",
            0,
            WRITER_MODEL,
            f"Follow-ups from Reviewer approval: {'; '.join(wanted)}",
            "FOLLOWUPS_ADDED",
            f"+{len(written)} task files ({', '.join(path.name for path in written)})",
        )
        print(f"FOLLOWUPS ADDED for {task['id']}: {', '.join(path.name for path in written)}", flush=True)

    def _run_task(self, task_path: Path) -> None:
        task = parse_task_file(task_path)
        self.control.set("task", task["id"])
        self._clear_pending()
        print(f"TASK START {task['id']}: {task['title']}", flush=True)
        review: dict[str, Any] | None = None
        writer: dict[str, Any] | None = None
        critique: str | None = None
        approved = False
        for round_no in range(1, MAX_REVIEW_ROUNDS + 1):
            self.control.check()
            writer = self._writer_round(task, critique, round_no, final_fix=False)
            diff = self._build_diff()
            review = self._reviewer_round(task, writer, diff, round_no, critique)
            self.logger.log(
                task["id"],
                "task",
                round_no,
                f"{WRITER_MODEL} + {REVIEWER_MODEL}",
                f"Writer: {writer['summary']} | Reviewer: {review['summary']}",
                review["decision"],
                writer["size_impact"],
            )
            if review["decision"] == "APPROVED":
                approved = True
                break
            critique = review["critique"] or review["summary"]
        if not approved:
            self.control.check()
            writer = self._writer_round(task, critique, MAX_REVIEW_ROUNDS, final_fix=True)
            self.logger.log(
                task["id"],
                "task_cap_fix",
                MAX_REVIEW_ROUNDS,
                WRITER_MODEL,
                f"Writer: {writer['summary']} | applied Reviewer's last critique once after round cap",
                "CAP_FIX_APPLIED",
                writer["size_impact"],
            )
        if approved and review is not None and review["follow_up_requests"]:
            self._add_followups(task, review["follow_up_requests"], review["summary"])
        if not self._build_diff().strip():
            raise BlockedError(f"{task['id']} finished with an empty diff")
        self.control.check()
        shutil.move(str(task_path), str(self.done_dir / task_path.name))
        assert writer is not None
        subject = one_line(f"feat(game): {task['id']} {task['title']}", 100)
        body = f"{writer['summary']}\n\nSize impact: {writer['size_impact']}"
        sha = self._commit_push(subject, body)
        print(f"TASK DONE {task['id']} commit={sha[:10]}", flush=True)


    # ---------- improvement passes and build gate ----------

    def _improvement_task(self, number: int) -> dict[str, Any]:
        text = (
            f"IMPROVEMENT PASS {number}. All planned tasks are done.\n"
            "Inspect the largest assets and largest scripts below, plus current code. Make one small change that "
            "reduces build/download size or improves runtime performance without breaking existing features or "
            "brief budgets. Keep changes original and single-player. The change is kept only if the GitHub Actions "
            "Android build passes; otherwise it is reverted."
        )
        return {"id": f"improvement-{number}", "title": f"Improvement pass {number}", "text": text, "files": []}

    def _improvement_writer_round(
        self, number: int, task: dict[str, Any], critique: str | None, round_no: int, final_fix: bool
    ) -> dict[str, Any]:
        brief = read_brief(self.root)
        inventory = largest_inventory(self.root)
        failed = self.failed_improvements[-6:]
        failed_text = "\n".join(f"- {item}" for item in failed) if failed else "- none yet"
        context = collect_code_context(self.root, [], self.config.code_char_budget)
        parts = [
            f"GAME_BRIEF:\n{brief}",
            f"IMPROVEMENT PASS {number}. All planned tasks are complete.\n"
            "Make one small size or performance improvement. The change is kept only if the Android build passes.",
            inventory,
            f"PREVIOUS FAILED IMPROVEMENTS (do not repeat these):\n{failed_text}",
            context,
            f"REVIEW ROUND: {round_no} of {MAX_REVIEW_ROUNDS}.",
        ]
        if critique:
            parts.append(f"REVIEWER CRITIQUE TO FIX (highest priority):\n{critique}")
        if final_fix:
            parts.append(
                "The 6-round review cap was reached. This is the single mandatory fix: apply the reviewer's "
                "last critique once, keep it small, and do not rewrite the project."
            )
        elif not critique:
            parts.append("Return only the JSON change set for the best small improvement.")
        else:
            parts.append("Fix the reviewer's critique with one small change and return only the JSON change set.")
        return self._call_writer_and_apply("improvement_writer", IMPROVEMENT_SYSTEM, "\n\n".join(parts))

    def _revert_commit(self, sha: str) -> None:
        reverted = self._git("revert", "--no-edit", sha, check=False)
        if reverted.returncode != 0:
            self._git("revert", "--abort", check=False)
            raise BlockedError(f"failed to revert unverified improvement {sha[:10]}: {one_line(reverted.stderr, 240)}")
        last = ""
        for attempt in range(1, 4):
            pushed = self._git("push", "origin", "HEAD:main", check=False)
            if pushed.returncode == 0:
                return
            last = one_line(pushed.stderr or pushed.stdout, 240)
            if attempt < 3:
                time.sleep(2)
        raise BlockedError(f"reverted {sha[:10]} locally but could not push revert: {last}")

    def _wait_for_github_build(self, sha: str) -> tuple[str, str]:
        if shutil.which("gh") is None:
            return "GATE_ERROR", "GitHub CLI (gh) is required to verify improvement builds"
        started = time.monotonic()
        gh_failures = 0
        last_error = ""
        while True:
            if self.control.stop_requested():
                return "STOPPED", "STOP file found while waiting for build"
            if self.deadline.remaining() <= 5:
                return "TIME_LIMIT", "session runtime limit reached while waiting for build"
            if time.monotonic() - started >= self.config.build_timeout_seconds:
                return "TIMEOUT", f"build did not finish within {self.config.build_timeout_seconds}s"
            try:
                completed = subprocess.run(
                    [
                        "gh", "run", "list", "--workflow", "build.yml", "--branch", "main", "--limit", "30",
                        "--json", "databaseId,headSha,status,conclusion,createdAt",
                    ],
                    cwd=self.root,
                    text=True,
                    encoding="utf-8",
                    errors="replace",
                    capture_output=True,
                    timeout=60,
                )
            except (OSError, subprocess.TimeoutExpired) as exc:
                completed = None
                last_error = one_line(exc, 240)
            if completed is not None and completed.returncode == 0:
                try:
                    runs = json.loads(completed.stdout)
                    gh_failures = 0
                except (json.JSONDecodeError, TypeError) as exc:
                    runs = []
                    gh_failures += 1
                    last_error = f"bad gh JSON: {one_line(exc, 160)}"
                if gh_failures == 0:
                    matches = [run for run in runs if isinstance(run, dict) and run.get("headSha") == sha]
                    if matches:
                        run = matches[0]
                        status = str(run.get("status", ""))
                        if status == "completed":
                            conclusion = str(run.get("conclusion") or "unknown")
                            run_id = run.get("databaseId", "?")
                            if conclusion == "success":
                                return "PASSED", f"run {run_id} conclusion=success"
                            return "FAILED", f"run {run_id} conclusion={conclusion}"
            else:
                gh_failures += 1
                if completed is not None:
                    last_error = one_line(completed.stderr or completed.stdout, 240)
            if gh_failures >= 3:
                return "GATE_ERROR", f"gh run lookup failed 3 times: {last_error or 'unknown error'}"
            sleep_for = min(
                self.config.build_poll_seconds,
                max(0.0, self.deadline.remaining() - 1.0),
                max(0.0, self.config.build_timeout_seconds - (time.monotonic() - started)),
            )
            wake_at = time.monotonic() + sleep_for
            while time.monotonic() < wake_at:
                if self.control.stop_requested():
                    return "STOPPED", "STOP file found while waiting for build"
                if self.deadline.remaining() <= 5:
                    return "TIME_LIMIT", "session runtime limit reached while waiting for build"
                time.sleep(min(1.0, max(0.0, wake_at - time.monotonic())))

    def _run_improvement(self, number: int) -> None:
        task = self._improvement_task(number)
        task_id = task["id"]
        self.control.set("improvement", task_id)
        self._clear_pending()
        print(f"IMPROVEMENT PASS {number} START (largest assets/scripts)", flush=True)
        review: dict[str, Any] | None = None
        writer: dict[str, Any] | None = None
        critique: str | None = None
        approved = False
        for round_no in range(1, MAX_REVIEW_ROUNDS + 1):
            self.control.check()
            writer = self._improvement_writer_round(number, task, critique, round_no, final_fix=False)
            diff = self._build_diff()
            review = self._reviewer_round(task, writer, diff, round_no, critique)
            self.logger.log(
                task_id,
                "improvement",
                round_no,
                f"{WRITER_MODEL} + {REVIEWER_MODEL}",
                f"Writer: {writer['summary']} | Reviewer: {review['summary']}",
                review["decision"],
                writer["size_impact"],
            )
            if review["decision"] == "APPROVED":
                approved = True
                break
            critique = review["critique"] or review["summary"]
        if not approved:
            self.control.check()
            writer = self._improvement_writer_round(number, task, critique, MAX_REVIEW_ROUNDS, final_fix=True)
            self.logger.log(
                task_id,
                "improvement_cap_fix",
                MAX_REVIEW_ROUNDS,
                WRITER_MODEL,
                f"Writer: {writer['summary']} | applied Reviewer's last critique once after round cap",
                "CAP_FIX_APPLIED",
                writer["size_impact"],
            )
        if not self._build_diff().strip():
            raise BlockedError(f"{task_id} finished with an empty diff")
        self.control.check()
        assert writer is not None
        subject = one_line(f"perf(game): improvement pass {number} - {writer['summary']}", 100)
        body = f"{writer['summary']}\n\nSize impact: {writer['size_impact']}"
        sha = self._commit_push(subject, body)

        # Build verification gate: the commit stays only if GitHub Actions succeeds.
        self.control.set("build_gate", task_id)
        if self.build_verifier is not None:
            result, detail = self.build_verifier(sha)
        else:
            result, detail = self._wait_for_github_build(sha)
        self.control.set("improvement", task_id)
        if result == "PASSED":
            self.logger.log(
                task_id, "improvement_gate", 0, "github-actions",
                f"Build passed for {sha[:10]}: {detail}", "BUILD_PASSED", writer["size_impact"],
            )
            print(f"IMPROVEMENT KEPT {task_id} commit={sha[:10]} build=PASSED", flush=True)
            return
        self._revert_commit(sha)
        self.failed_improvements.append(f"pass {number}: {writer['summary']} (build {result}: {detail})")
        self.logger.log(
            task_id, "improvement_gate", 0, "github-actions",
            f"Reverted {sha[:10]}; build gate result {result}: {detail}", "BUILD_GATE_REVERTED", writer["size_impact"],
        )
        if result == "STOPPED":
            raise StopRequested("STOP file found during build gate")
        if result == "TIME_LIMIT":
            raise TimeLimitReached("runtime limit reached during build gate")
        if result == "GATE_ERROR":
            raise BlockedError(f"build gate error: {detail}")
        print(f"IMPROVEMENT REVERTED {task_id}: build {result} ({one_line(detail, 160)})", flush=True)


def main(argv: list[str] | None = None) -> int:
    parser = argparse.ArgumentParser(description="Writer/Reviewer build loop for the Unity Android game.")
    parser.parse_args(argv)
    root = Path(__file__).resolve().parents[1]
    config = Config.from_env(root)
    api_key = os.environ.get("NVIDIA_API_KEY", "").strip()
    if not api_key:
        print("NVIDIA_API_KEY is not set. Add it as a Codespaces secret or environment variable.", flush=True)
        return 2
    deadline = Deadline(config.max_runtime_seconds)
    limiter = RateLimiter(config.rate_interval_seconds, deadline)
    client = NvidiaClient(config, api_key, limiter, deadline)
    try:
        client.validate_models()
    except ModelNotFoundError as exc:
        print(f"MODEL CHECK FAILED: {exc}", flush=True)
        return 2
    except TimeLimitReached as exc:
        print(f"RUNTIME LIMIT REACHED: {exc}. Exiting cleanly.", flush=True)
        return 0
    except NvidiaAPIError as exc:
        print(f"NVIDIA API CHECK FAILED: {one_line(exc, 300)}", flush=True)
        return 2
    print(f"Models verified: writer={WRITER_MODEL} reviewer={REVIEWER_MODEL} base={config.base_url}", flush=True)
    loop = Loop(config, client, deadline)
    return loop.run()


if __name__ == "__main__":
    sys.exit(main())
