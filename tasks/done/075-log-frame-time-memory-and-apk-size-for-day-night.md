# 075 - Log frame time, memory, and APK size for day/night acceptance test

## Goal
Run the acceptance test on a low-end Android device (or emulator) and record frame time, memory usage, and APK size.

## Acceptance Test
A log file or CI artifact contains: average frame time (ms), peak memory (MB), and APK size (MB) for the day/night cycle build. Values must meet 30 FPS target and memory budget.

## Size / Performance Limit
Logging overhead only; must not exceed 5 ms/frame during capture.

## Files Likely to Change
- `game/Assets/Editor/BuildLogger.cs`
- `game/Logs/daynight_perf.log`
