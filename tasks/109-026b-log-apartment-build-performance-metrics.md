# 109 - 026b. Log apartment build performance metrics

## Goal
Build the apartment scene (or a minimal build containing it) and log frame time, memory usage, and APK/AAB size to satisfy the acceptance test requirements.

## Acceptance Test
Run a build (or use existing CI) that includes the apartment; capture frame time (ms), memory (MB), and APK size (MB); write results to a log file or console output.

## Size / Performance Limit
Build must stay under 200 MB base; apartment scene <5 MB.

## Files Likely to Change
- `game/Assets/Editor/BuildPerformanceLogger.cs`
- `game/Assets/Scenes/Interior_Apartment.unity`
