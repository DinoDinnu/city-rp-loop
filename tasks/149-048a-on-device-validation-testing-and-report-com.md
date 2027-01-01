# 149 - 048a. On-device validation testing and report completion

## Goal
Run the built game on a 2-4 GB RAM Android device, capture screenshots of all districts, measure FPS/memory/battery/thermal, and fill in ValidationReport.md with actual values

## Acceptance Test
ValidationReport.md contains measured FPS (target ≥30 avg), memory (<1.5 GB), battery drain per 10 min, thermal state, and screenshot paths for all 7 districts; build installs and runs without crashes

## Size / Performance Limit
Test session ≤30 min on device; report file <50 KB

## Files Likely to Change
- `game/Assets/Scripts/Core/ValidationReport.md`
- `game/Assets/Scenes/Main.unity`
