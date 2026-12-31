# 090 - 019b. Low-end device 20-car intersection performance test

## Goal
Run the 20-car intersection test on a low-end Android device (2-4 GB RAM) and log frame time, memory usage, and APK size to validate performance targets.

## Acceptance Test
Test executed on target device; logs show 30 FPS average, memory within 1.5 GB, APK size under 200 MB base; screenshot of intersection captured.

## Size / Performance Limit
30 FPS; memory <=1.5 GB; APK <=200 MB base.

## Files Likely to Change
- `game/Assets/Tests/TrafficIntersectionTest.cs`
- `game/Assets/Editor/PerformanceLogging.cs`
