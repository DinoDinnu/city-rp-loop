# 087 - Log APK size, frame time, and memory after CharacterCreator integration

## Goal
Capture build metrics (APK size, average frame time, peak memory) once CharacterCreator UI is wired up, to satisfy the acceptance test logging requirement.

## Acceptance Test
CI/build log contains APK size (MB), average frame time (ms), and peak memory (MB) for a low-end device run; values within targets (<200 MB base, 30 FPS, <1.5 GB).

## Size / Performance Limit
No code size increase; logging only.

## Files Likely to Change
- `game/Assets/Editor/BuildMetricsLogger.cs`
- `game/Assets/Scripts/Core/PerformanceMonitor.cs`
