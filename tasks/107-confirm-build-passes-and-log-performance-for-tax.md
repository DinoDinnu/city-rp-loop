# 107 - Confirm build passes and log performance for TaxiJob

## Goal
Run a development build on a low-end Android device (or emulator), capture a screenshot of the fare UI, and log frame time (target 30 FPS), memory usage, and APK size.

## Acceptance Test
Build succeeds (APK/AAB generated). On device, play through a taxi trip, see fare UI at drop-off. Take screenshot. Use Unity Profiler or adb logcat to capture average frame time (<=33ms), memory (<=1.5GB), and record APK size. Log all three metrics.

## Size / Performance Limit
No asset additions. Only build and test. Ensure APK size increase from this task is negligible (<5 MB).

## Files Likely to Change
- `game/Assets/Scripts/Jobs/TaxiJob.cs`
- `game/Assets/Scripts/Jobs/JobManager.cs`
- `game/Assets/Editor/BuildPerformanceLogger.cs`
