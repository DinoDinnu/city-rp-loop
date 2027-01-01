# 126 - 034c. Low-end device performance logging

## Goal
Log frame time, memory, and APK size on a low-end Android target (2-4 GB RAM) to confirm 30 FPS and <1.5 GB memory for the residential district.

## Acceptance Test
Performance log shows average frame time <=33 ms, memory <=1.5 GB, APK size logged; test runs on device or emulator matching target spec.

## Size / Performance Limit
No APK size increase; <=1 file changed (performance logger).

## Files Likely to Change
- `game/Assets/Tests/PerformanceLogger.cs`
