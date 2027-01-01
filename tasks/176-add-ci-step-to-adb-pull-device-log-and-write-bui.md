# 176 - Add CI step to adb-pull device log and write build_metrics.log

## Goal
Create CI documentation or a script that pulls the runtime metrics from the device via adb and writes average frame time and peak memory into build_metrics.log, replacing PENDING placeholders.

## Acceptance Test
CI pipeline produces a build_metrics.log with actual numeric values for average frame time (ms) and peak memory (MB) instead of PENDING placeholders.

## Size / Performance Limit
CI-side only; no runtime overhead.

## Files Likely to Change
- `.github/workflows/build.yml`
- `game/Assets/Editor/BuildLogger.cs`
