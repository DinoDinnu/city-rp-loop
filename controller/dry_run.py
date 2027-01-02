#!/usr/bin/env python3
"""Offline dry run: real loop, real local git remote, mocked NVIDIA calls.

Proves: Writer -> Reviewer debate -> fix -> approval -> commit/push -> move task,
followed by one improvement pass gated on a mocked build, then clean STOP exit.
Also runs a second sandbox proving STOP is checked before the first round.
No API key is read and no network request is made.
"""

from __future__ import annotations

import json
import shutil
import subprocess
import sys
import tempfile
import time
from datetime import datetime, timezone
from pathlib import Path

HERE = Path(__file__).resolve().parent
REPO_ROOT = HERE.parent
sys.path.insert(0, str(HERE))

from loop import (  # noqa: E402
    REVIEWER_MODEL,
    WRITER_MODEL,
    Config,
    Deadline,
    Loop,
    RateLimiter,
    parse_json_object,
    validate_writer_schema,
)

FAKE_TASK = """# 001 - Fake City Clock

## Goal
Add a tiny CityClock MonoBehaviour with an hour field and a method that advances the hour.

## Acceptance Test
Build passes; EditMode test for hour wrapping passes; screenshot checked; frame time and memory logged.

## Size / Performance Limit
+1 small C# file under 100 lines; no new textures, audio, or scenes; 30 FPS target unaffected; memory +0 MB.

## Files Likely to Change
- `game/Assets/Scripts/CityClock.cs`
"""

V1 = """using UnityEngine;

public class CityClock : MonoBehaviour
{
    public int Hour = 8;
}
"""

V2 = """using UnityEngine;

public class CityClock : MonoBehaviour
{
    public int Hour = 8;

    public void AdvanceHour()
    {
        Hour = (Hour + 1) % 24;
    }
}
"""

V3 = V2.replace("    public int Hour = 8;", "    [Range(0, 23)] public int Hour = 8;")


class MockNvidiaClient:
    def __init__(self, limiter: RateLimiter):
        self.limiter = limiter
        self.calls: list[dict[str, object]] = []
        self.counts: dict[str, int] = {}

    def validate_models(self) -> None:
        assert WRITER_MODEL == "nvidia/nemotron-3-ultra-550b-a55b"
        assert REVIEWER_MODEL == "nvidia/nemotron-3.5-super-vl-120b-a12b"

    @staticmethod
    def _kind(messages: list[dict[str, object]]) -> str:
        system = str(messages[0]["content"])
        user = messages[1]["content"]
        user_text = user[0]["text"] if isinstance(user, list) else str(user)
        if system.startswith("You are the WRITER model in an automated build loop"):
            return "task_writer"
        if system.startswith("You are the WRITER in an improvement pass"):
            return "improvement_writer"
        if system.startswith("You are the REVIEWER model"):
            return "improvement_reviewer" if "IMPROVEMENT PASS" in user_text else "task_reviewer"
        raise AssertionError("unexpected mocked call kind")

    def chat(
        self,
        model: str,
        messages: list[dict[str, object]],
        max_tokens: int,
        reasoning_effort: str | None = None,
    ) -> str:
        assert model in (WRITER_MODEL, REVIEWER_MODEL)
        if model == WRITER_MODEL:
            assert reasoning_effort is None
        self.limiter.wait()
        now = time.monotonic()
        kind = self._kind(messages)
        number = self.counts.get(kind, 0) + 1
        self.counts[kind] = number
        self.calls.append({"time": now, "model": model, "kind": kind})
        print(f"MOCK API call {len(self.calls)}: {kind} -> {model}", flush=True)

        if kind == "task_writer":
            if number == 1:
                body = {
                    "summary": "Add a small CityClock component with an hour field.",
                    "size_impact": "+1 C# file, 7 lines",
                    "changes": [{"action": "write", "path": "game/Assets/Scripts/CityClock.cs", "content": V1}],
                }
            else:
                body = {
                    "summary": "Add AdvanceHour() to wrap the hour at 24.",
                    "size_impact": "+7 lines in CityClock.cs",
                    "changes": [{
                        "action": "edit",
                        "path": "game/Assets/Scripts/CityClock.cs",
                        "search": "    public int Hour = 8;\n}",
                        "replace": "    public int Hour = 8;\n\n    public void AdvanceHour()\n    {\n        Hour = (Hour + 1) % 24;\n    }\n}",
                    }],
                }
            return json.dumps(body)

        if kind == "task_reviewer":
            if number == 1:
                body = {
                    "decision": "CHANGES_REQUESTED",
                    "summary": "Clock field exists but has no behavior yet.",
                    "critique": "Add a public AdvanceHour() that increments Hour and wraps from 23 back to 0. Keep it one small edit.",
                    "size_estimate": "+7 lines",
                    "follow_up_requests": [],
                }
            else:
                body = {
                    "decision": "APPROVED",
                    "summary": "Small compilable clock with correct 24-hour wrapping.",
                    "critique": "",
                    "size_estimate": "+7 lines",
                    "follow_up_requests": [],
                }
            return json.dumps(body)

        if kind == "improvement_writer":
            if number == 1:
                body = {
                    "summary": "Guard CityClock.Hour with the Inspector Range attribute.",
                    "size_impact": "+0 files, ~10 bytes; prevents invalid hour values in the Inspector",
                    "changes": [{
                        "action": "edit",
                        "path": "game/Assets/Scripts/CityClock.cs",
                        "search": "    public int Hour = 8;",
                        "replace": "    [Range(0, 23)] public int Hour = 8;",
                    }],
                }
            else:
                body = {
                    "summary": "Guard CityClock.Hour with the Inspector Range attribute.",
                    "size_impact": "+0 files, ~10 bytes; prevents invalid hour values in the Inspector",
                    "changes": [{
                        "action": "write",
                        "path": "game/Assets/Scripts/CityClock.cs",
                        "content": V3,
                    }],
                }
            return json.dumps(body)

        return json.dumps({
            "decision": "APPROVED",
            "summary": "Range guard is a tiny safe improvement; no assets added.",
            "critique": "",
            "size_estimate": "+0 files, ~10 bytes",
            "follow_up_requests": [],
        })


def git(cwd: Path, *args: str) -> str:
    completed = subprocess.run(
        ["git", *args], cwd=cwd, text=True, encoding="utf-8", errors="replace", capture_output=True
    )
    if completed.returncode != 0:
        raise RuntimeError(f"git {' '.join(args)} failed: {completed.stderr or completed.stdout}")
    return completed.stdout.strip()


def make_sandbox(base: Path) -> tuple[Path, Path]:
    bare = base / "remote.git"
    root = base / "repo"
    bare.mkdir(parents=True)
    git(bare, "init", "--bare", "--initial-branch=main")
    root.mkdir()
    git(root, "init", "--initial-branch=main")
    git(root, "config", "user.name", "Dry Run")
    git(root, "config", "user.email", "dry-run@example.invalid")
    for folder in ("game/Screenshots", "controller", "logs", "tasks/done"):
        (root / folder).mkdir(parents=True, exist_ok=True)
    (root / ".gitignore").write_text(
        ".env\n.env.*\nSTOP\nlogs/rounds.jsonl\nlogs/blocked.txt\n"
        "controller/heartbeat.txt\ncontroller/loop.lock\nlogs/loop.out\nlogs/watchdog.log\nlogs/incidents/\n",
        encoding="utf-8", newline="\n",
    )
    (root / "GAME_BRIEF.md").write_text(
        (REPO_ROOT / "GAME_BRIEF.md").read_text(encoding="utf-8"), encoding="utf-8", newline="\n"
    )
    (root / "game" / "README.md").write_text("# Placeholder\n", encoding="utf-8", newline="\n")
    (root / "game" / "Screenshots" / ".gitkeep").write_text("", encoding="utf-8", newline="\n")
    (root / "logs" / ".gitkeep").write_text("", encoding="utf-8", newline="\n")
    (root / "tasks" / "001-fake-city-clock.md").write_text(FAKE_TASK, encoding="utf-8", newline="\n")
    git(root, "add", "-A")
    git(root, "commit", "-m", "chore: dry-run sandbox")
    git(root, "remote", "add", "origin", str(bare))
    git(root, "push", "-u", "origin", "main")
    return root, bare


def run_loop_scenario(root: Path, base: Path, write_stop_after_build: bool):
    deadline = Deadline(120)
    config = Config(root=root, heartbeat_seconds=1.0, build_poll_seconds=0.01, code_char_budget=20_000)
    limiter = RateLimiter(config.rate_interval_seconds, deadline)
    client = MockNvidiaClient(limiter)
    build_calls: list[str] = []

    def build_verifier(sha: str) -> tuple[str, str]:
        build_calls.append(sha)
        print(f"MOCK BUILD GATE sha={sha[:10]} -> PASSED", flush=True)
        if write_stop_after_build:
            (root / "STOP").write_text("created by dry run after improvement build\n", encoding="utf-8")
        return "PASSED", "mock Android build passed"

    loop = Loop(config, client, deadline, build_verifier=build_verifier, heartbeat_interval=1.0)
    code = loop.run()
    return code, client, limiter, config, build_calls


def verify_scenario_one(root: Path, bare: Path, code: int, client, limiter, config) -> list[str]:
    failures: list[str] = []
    expected_calls = 6
    if code != 0:
        failures.append(f"expected exit 0, got {code}")
    if len(client.calls) != expected_calls:
        failures.append(f"expected {expected_calls} mocked API calls, got {len(client.calls)}")
    if (root / "tasks" / "001-fake-city-clock.md").exists():
        failures.append("task source still exists in tasks/")
    if not (root / "tasks" / "done" / "001-fake-city-clock.md").exists():
        failures.append("tasks/done/001-fake-city-clock.md missing")
    if git(root, "status", "--porcelain"):
        failures.append("working tree is not clean after STOP")
    if git(root, "rev-parse", "HEAD") != git(bare, "rev-parse", "main"):
        failures.append("local main is not pushed to the remote")
    log = git(root, "log", "--oneline", "--reverse")
    if "feat(game): 001" not in log:
        failures.append("task commit missing")
    if "perf(game): improvement pass 1" not in log:
        failures.append("improvement commit missing")
    if "Revert" in log:
        failures.append("unexpected revert in successful improvement scenario")
    clock = (root / "game" / "Assets" / "Scripts" / "CityClock.cs").read_text(encoding="utf-8")
    if "AdvanceHour()" not in clock or "[Range(0, 23)]" not in clock:
        failures.append("final CityClock.cs does not contain both fixes")
    rounds_path = root / "logs" / "rounds.jsonl"
    if not rounds_path.exists():
        failures.append("logs/rounds.jsonl missing")
        rounds: list[dict[str, object]] = []
    else:
        rounds = [json.loads(line) for line in rounds_path.read_text(encoding="utf-8").splitlines() if line.strip()]
    required = {"time", "task", "model", "summary", "decision", "estimated_size_impact"}
    if len(rounds) != 4:
        failures.append(f"expected 4 log entries (2 task rounds, 1 improvement round, 1 build gate), got {len(rounds)}")
    for entry in rounds:
        if not required.issubset(entry):
            failures.append(f"log entry missing required fields: {entry}")
            break
    text = rounds_path.read_text(encoding="utf-8") if rounds_path.exists() else ""
    if "Never use GTA" in text or "GAME_BRIEF:" in text:
        failures.append("prompt content leaked into rounds.jsonl")
    if not (root / "STOP").exists():
        failures.append("STOP file not created by dry run")
    starts = limiter.call_starts
    gaps = [b - a for a, b in zip(starts, starts[1:])]
    min_gap = min(gaps) if gaps else 0.0
    print("", flush=True)
    print("DRY RUN 1 VERIFICATION", flush=True)
    print(f"- model calls: {len(client.calls)} (task writer/reviewer x2, improvement writer/reviewer x1)", flush=True)
    floor = 60.0 / config.max_requests_per_minute
    print(
        f"- rate limit: 30 RPM hard floor {floor:.2f}s, pacing target {config.rate_interval_seconds:.2f}s; "
        f"observed min gap {min_gap:.3f}s",
        flush=True,
    )
    for gap in gaps:
        print(f"  gap {gap:.3f}s", flush=True)
    if gaps and min_gap < floor:
        failures.append(f"rate limit spacing too small: {min_gap:.3f}s < {floor:.3f}s")
    print(f"- git log (pushed to local bare remote):\n{log}", flush=True)
    print(f"- rounds.jsonl entries: {len(rounds)}", flush=True)
    for entry in rounds:
        print(
            f"  {entry['task']} | {entry['phase']} | r{entry['round']} | "
            f"{entry['decision']} | {entry['estimated_size_impact']}",
            flush=True,
        )
    print(f"- tasks/done: {sorted(p.name for p in (root / 'tasks' / 'done').glob('*.md'))}", flush=True)
    print(f"- STOP exists: {(root / 'STOP').exists()}; working tree clean: {not git(root, 'status', '--porcelain')}", flush=True)
    return failures


def main() -> int:
    failures: list[str] = []
    try:
        validated = validate_writer_schema({
            "changes": [{
                "action": "write",
                "path": "game/Assets/Scripts/Test.cs",
                "content": "class Test {}\n",
            }]
        })
        if not validated["summary"] or not validated["size_impact"]:
            failures.append("writer schema fallbacks should produce non-empty metadata")
        single = validate_writer_schema({
            "action": "edit",
            "path": "game/Assets/Scripts/Test.cs",
            "search": "old",
            "replace": "new",
        })
        if len(single["changes"]) != 1 or single["changes"][0]["action"] != "edit":
            failures.append("single change object should normalize into changes list")
        parsed_raw = parse_json_object('{"content":"line1\nline2"}')
        if parsed_raw.get("content") != "line1\nline2":
            failures.append("lenient JSON parser should accept raw newlines in strings")
        repaired = parse_json_object(
            '{"changes":[{"action":"write","path":"game/X.cs",'
            '"content":"var s = $"NPC_{i}";"}]}'
        )
        if 'var s = $"NPC_{i}";' not in repaired["changes"][0]["content"]:
            failures.append("JSON repair should escape unescaped quotes inside code strings")
    except Exception as exc:
        failures.append(f"writer schema fallback failed: {type(exc).__name__}: {exc}")
    print("=== DRY RUN 1: fake task, mocked API, rate limit, improvement gate, STOP after pass ===", flush=True)
    with tempfile.TemporaryDirectory(prefix="loop-dry-run-") as temp:
        base = Path(temp)
        root, bare = make_sandbox(base)
        code, client, limiter, config, build_calls = run_loop_scenario(root, base, write_stop_after_build=True)
        if len(build_calls) != 1:
            failures.append(f"expected 1 mock build gate call, got {len(build_calls)}")
        failures.extend(verify_scenario_one(root, bare, code, client, limiter, config))

    print("", flush=True)
    print("=== DRY RUN 2: STOP already exists before the first round ===", flush=True)
    with tempfile.TemporaryDirectory(prefix="loop-dry-run-stop-") as temp:
        base = Path(temp)
        root, _bare = make_sandbox(base)
        (root / "STOP").write_text("stop immediately\n", encoding="utf-8")
        deadline = Deadline(30)
        config = Config(root=root, heartbeat_seconds=1.0)
        limiter = RateLimiter(config.rate_interval_seconds, deadline)
        client = MockNvidiaClient(limiter)
        loop = Loop(config, client, deadline, heartbeat_interval=1.0)
        code = loop.run()
        clean = not git(root, "status", "--porcelain")
        print(f"DRY RUN 2 VERIFICATION: exit={code}, model calls={len(client.calls)}, clean={clean}", flush=True)
        if code != 0:
            failures.append(f"STOP scenario exit code {code}")
        if client.calls:
            failures.append("STOP scenario made model calls")
        if not clean:
            failures.append("STOP scenario left a dirty tree")

    print("", flush=True)
    if failures:
        print("DRY RUN FAILED:", flush=True)
        for failure in failures:
            print(f"- {failure}", flush=True)
        return 1
    print("DRY RUN PASSED: loop, rate limiting, build gate, and STOP checks all verified.", flush=True)
    return 0


if __name__ == "__main__":
    sys.exit(main())
