# 082 - Log frame time, memory, and APK size for vertical slice acceptance test

## Goal
Capture and record performance metrics (frame time, memory usage) and build size (APK/AAB) for the vertical slice with 10 NPCs and taxi job.

## Acceptance Test
Test run on low-end device (or emulator) logs: average frame time <=33ms (30 FPS), memory <=1.5 GB, APK size <=200 MB base; results saved to build log.

## Size / Performance Limit
Logging overhead negligible; must not exceed performance budgets.

## Files Likely to Change
- `game/Assets/Editor/BuildPerformanceLogger.cs`
- `game/Assets/Scripts/Core/PerformanceMonitor.cs`
- `game/Assets/Editor/PostBuildSizeLogger.cs`
