# 012 - 012. Compression, atlases, size report

## Goal
ASTC textures, audio/mesh compression, texture atlases, automated size report per asset change.

## Acceptance Test
Build passes, tests pass; size report generated; screenshot unchanged visually; frame time and memory logged.

## Size / Performance Limit
Base under 200 MB; report lists per-asset sizes.

## Files Likely to Change
- `game/Assets/Editor/SizeReport.cs`
- `game/Assets/Settings/`
- `game/ci/size_report.sh`
