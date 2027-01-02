# 187 - Unify build_metrics.log paths for editor build-time and runtime device logging

## Goal
Make PerformanceMonitor write runtime metrics to a standardized device path (/sdcard/Android/data/<package>/files/build_metrics.log) that matches the naming convention used by PostBuildSizeLogger, and add a CI/adb pull step to merge device logs with the build output log for unified metrics collection.

## Acceptance Test
1. Build the project; PostBuildSizeLogger creates build_metrics.log in the build output directory with APK size.
2. Run on device/emulator; PerformanceMonitor appends frame time and memory samples to /sdcard/Android/data/com.company.mobileRP/files/build_metrics.log.
3. CI/adb pull retrieves the device log and appends it to the build output log, producing a single combined build_metrics.log with both build-time and runtime metrics.
4. Verify combined log contains: APK size, average frame time <=33ms, peak memory <=1.5GB.

## Size / Performance Limit
Negligible overhead; file I/O only at sample intervals (every 30s) and session end. No impact on frame budget.

## Files Likely to Change
- `game/Assets/Scripts/Core/PerformanceMonitor.cs`
- `game/Assets/Editor/PostBuildSizeLogger.cs`
- `game/Assets/Editor/BuildMetricsCollector.cs`
