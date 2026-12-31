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
python controller/loop.py
```

On the first run, if there are no task files, the Writer creates the ordered task list from `GAME_BRIEF.md`, the Reviewer checks ordering/missing steps/oversized tasks (max 2 planning rounds), and the task files are committed under `tasks/`. Then each task runs up to 6 Writer/Reviewer rounds, is committed, pushed, and moved to `tasks/done/`. When all tasks are done, improvement passes continue until `STOP` exists.

Offline proof without any API key or network call:

```bash
python controller/dry_run.py
```

It runs the real loop against temporary local git repositories with mocked model replies.

## Stop

Create an empty file named `STOP` in the repository root (`touch STOP`, or create `STOP` in the editor). The loop checks it before every round and during build-gate waits, reverts uncommitted loop changes, and exits cleanly. `STOP` is gitignored.

## Logs

- `logs/rounds.jsonl` - one JSON line per planning/task/improvement round plus build-gate result, with `time`, `task`, `phase`, `round`, `model`, `summary`, `decision`, `estimated_size_impact`. Full prompts are never logged.
- `logs/blocked.txt` - reason written when the same error class happens 3 times in a row, rate limiting persists after 5 retries, or a push/build-gate operation cannot recover.
- Both files are runtime logs and are gitignored.

Other limits: 30 NVIDIA requests/minute across both models (paced with extra margin, 429 retries use exponential backoff, max 5), 6 review rounds per task (then the Reviewer's last critique is applied once), 11-hour session cap, and only `game/` files may be edited by the Writer.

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
