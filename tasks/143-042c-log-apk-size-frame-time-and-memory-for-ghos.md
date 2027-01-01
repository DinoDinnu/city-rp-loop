# 143 - 042c. Log APK size, frame time, and memory for ghost import acceptance test

## Goal
Extend build logging script to capture APK size, average frame time, and peak memory during ghost import/export screenshot test on low-end device (or emulator profile).

## Acceptance Test
CI/build log shows APK size delta, frame time (ms), and memory (MB) for the ghost import test scene; values within limits (APK <200 MB, frame time <33 ms, memory <1.5 GB).

## Size / Performance Limit
Logging script <2 KB; no runtime overhead in game build.

## Files Likely to Change
- `game/Assets/Editor/BuildPerformanceLogger.cs`
- `game/Assets/Scripts/Ghost/GhostImportExport.cs`
