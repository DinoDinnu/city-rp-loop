# City RP Loop

Automated Writer -> Reviewer build loop for the original Unity Android game described in [GAME_BRIEF.md](GAME_BRIEF.md).

- **Writer:** `nvidia/nemotron-3-ultra-550b-a55b`
- **Reviewer (vision):** `nvidia/nemotron-3.5-super-vl-120b-a12b`
- **NVIDIA OpenAI-compatible base URL:** `https://integrate.api.nvidia.com/v1` (model IDs verified against `GET /v1/models` on 2026-12-29; the loop re-checks them at startup and stops if either is missing).
- **Android builds:** GitHub Actions only (`game-ci/unity-builder@v4`); the Unity editor does not run in Codespaces.

## Start

1. Make sure the repository is on branch `main`, has an `origin` remote, and the working tree is clean.
2. Add the secrets listed below.
3. From the repository root:

```bash
python controller/watchdog.py
```

`controller/watchdog.py` starts the build loop (`controller/loop.py`) as a separate child process and monitors it every 5 seconds. You can still run `python controller/loop.py` directly if you do not want the watchdog, but the watchdog is the recommended way to run the loop unattended.

On the first run, if there are no task files, the Writer creates the ordered task list from `GAME_BRIEF.md`, the Reviewer checks ordering/missing steps/oversized tasks (max 2 planning rounds), and the task files are committed under `tasks/`. Then each task runs up to 6 Writer/Reviewer rounds, is committed, pushed, and moved to `tasks/done/`. When all tasks are done, improvement passes continue until `STOP` exists.

## Watchdog

`python controller/watchdog.py` starts the watchdog, which starts the loop and monitors it. Every 5 seconds a normal check reads `controller/heartbeat.txt` and `logs/rounds.jsonl` and verifies:

- heartbeat is under 3 minutes old,
- the loop process is alive,
- the last round advanced (a new line/timestamp appears; stale after 15 min, or 3 h while waiting on a build gate),
- git has no unresolved merge/rebase state,
- the current task file exists and is not half-written,
- free disk space is above 2 GB.

A normal pass appends one line to `logs/watchdog.log` and never calls an AI model.

If two consecutive checks fail (about 10 seconds), the watchdog writes an incident report to `logs/incidents/<time>.md` (state, last 20 log lines, git status, failing check) and tries one automatic fix: restart the loop, clear a stale `controller/loop.lock`, or restore a half-written task file from the last committed version. If it still fails, the watchdog calls the Writer model once with the incident file, applies its fix, restarts the loop, and logs the result. If two AI-assisted fixes fail in a row, the watchdog stops the loop, writes `logs/blocked.txt`, and exits.

Safety caps stop the loop and write `logs/blocked.txt` when exceeded: at most 20 watchdog restarts per hour, 10 model calls per hour, and 100 model calls per day. The watchdog never deletes the game project or git history.

`STOP` in the repository root stops both the watchdog and the loop. The loop also checks `STOP` itself before every round and during build-gate waits.

Offline proof without any API key or network call:

```bash
python controller/dry_run.py
```

It runs the real loop against temporary local git repositories with mocked model replies.

## Stop

Create an empty file named `STOP` in the repository root (`touch STOP`, or create `STOP` in the editor). `STOP` stops both the watchdog and the loop: the watchdog terminates the loop process and exits, and the loop itself checks `STOP` before every round and during build-gate waits, reverts uncommitted loop changes, and exits cleanly. `STOP` is gitignored.

## Logs

- `logs/rounds.jsonl` - one JSON line per planning/task/improvement round plus build-gate result, with `time`, `task`, `phase`, `round`, `model`, `summary`, `decision`, `estimated_size_impact`. Full prompts are never logged.
- `logs/blocked.txt` - reason written when the same error class happens 3 times in a row, rate limiting persists after 5 retries, a push/build-gate operation cannot recover, or a watchdog safety cap / two failed AI fixes stop the loop.
- `logs/watchdog.log` - one line per 5-second watchdog check plus escalation events (incidents, auto-fixes, restarts, model calls, blocked).
- `logs/incidents/<time>.md` - incident reports written when two consecutive checks fail; backups of AI-edited files go to `logs/incidents/backups/`.
- `controller/heartbeat.txt` and `controller/loop.lock` - runtime heartbeat JSON and single-instance lock written by the loop and read by the watchdog.
- `logs/loop.out` - loop stdout/stderr captured by the watchdog (used for incident log tails).
- All of these are runtime logs/state and are gitignored.

Other limits: 30 NVIDIA requests/minute across both models (paced with extra margin, 429 retries use exponential backoff, max 5), 6 review rounds per task (then the Reviewer's last critique is applied once), 11-hour session cap, and only `game/` files may be edited by the Writer.

## Optional Rust native library (R1-R4)

`native/` contains an optional Rust cdylib (`mobilerp_native`) with a small
stable C ABI (version 1) for CPU-heavy systems only:

- NPC decision scoring (`mrp_score_npcs`, batch, exact match with `UtilityAI`),
- daily schedule updates (`mrp_update_schedules`, matches `NPCDataFactory`),
- chunk load/unload planning (`mrp_plan_chunks`, used by `ChunkStreamer`),
- grid A* pathfinding (`mrp_astar`, used through `GridPathfinder`).

Every system has an identical pure-C# fallback in
`game/Assets/Scripts/Native/NativeAlgorithms.cs`. `NativeBridge` probes the
library once (`mrp_abi_version() == 1`) and falls back to C# if the library is
missing, has the wrong ABI/architecture, or throws - the game builds and runs
with or without the compiled `.so` files.

The prebuilt Android libraries live in
`game/Assets/Plugins/Android/libs/arm64-v8a/libmobilerp_native.so` and
`game/Assets/Plugins/Android/libs/armeabi-v7a/libmobilerp_native.so`. Rebuild
them with Android NDK r26b and rustup targets:

```bash
rustup target add aarch64-linux-android armv7-linux-androideabi
ANDROID_NDK_HOME=/path/to/android-ndk-r26b bash native/build-android.sh
```

`native/build-android.sh` runs `cargo test` first, then builds both ABIs and
copies the libraries into the Unity plugin folders. Benchmark evidence lives in
`logs/perf.csv`; run `dotnet run --project benchmarks/NativeBenchmark -c Release`
to append host results, and use `NativeDeviceBenchmark.RunAndWrite()` on a
cheap Android device to produce `perf_device.csv` for R3 (keep a Rust system
only when it saves at least 15% frame time or memory). GPU-first profiling
policy and the current URP mobile audit are in `docs/PERF_R4_GPU_FIRST.md`.

## Secrets to add

Codespaces secret (or environment variable) read by `controller/loop.py`:

- `NVIDIA_API_KEY`

Repository **Actions** secrets read by `.github/workflows/build.yml`:

- `UNITY_LICENSE` - contents of the Unity `.ulf` license file
- `UNITY_EMAIL` - Unity account email
- `UNITY_PASSWORD` - Unity account password

Never write these values into repository files. `.env` is gitignored.

## Android build

`.github/workflows/build.yml` runs on every push to `main` and can be started manually. It builds an Android App Bundle with `game-ci/unity-builder@v4` (`projectPath: game`, `androidExportType: androidAppBundle`, job timeout 350 minutes) and uploads:

- `android-build` artifact: `build/Android/*.aab` (and `*.apk` if produced)
- `screenshots` artifact: `game/Screenshots`

`game/` starts as a placeholder; task 001 creates the Unity project. The first build exists to validate the project scaffold and license setup.

Improvement-pass commits are pushed to `main`, then kept only if the matching `build.yml` run succeeds; otherwise the loop reverts and pushes the revert. This gate uses the GitHub CLI (`gh`), which is preinstalled/authenticated in Codespaces.

## Manual steps (one time)

1. Add `NVIDIA_API_KEY` to Codespaces secrets (or export it), and add `UNITY_LICENSE`, `UNITY_EMAIL`, `UNITY_PASSWORD` to the repository's Actions secrets.
2. Activate the Unity personal license once on a machine with Unity and save the resulting `.ulf` contents as `UNITY_LICENSE` (see GameCI's activation guide).
3. Use a public repository for free GitHub-hosted Actions minutes, or accept the private-repository minute limits/paid overage.
4. Set the Codespaces idle timeout to the maximum in your GitHub settings so the session does not stop early (the loop itself exits at 11 hours).
5. Say `START` before running `python controller/loop.py`.
