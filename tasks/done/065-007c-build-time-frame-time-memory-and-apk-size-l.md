# 065 - 007c. Build-time frame time, memory, and APK size logging

## Goal
Add a post-build script that logs frame time (from a short runtime test), memory usage, and APK/AAB size to satisfy the acceptance test requirements.

## Acceptance Test
CI build outputs a log file with: average frame time (ms), peak memory (MB), and APK/AAB size (MB); values within limits.

## Size / Performance Limit
Negligible runtime overhead; log file <1 MB.

## Files Likely to Change
- `game/Assets/Editor/BuildLogger.cs`
- `game/Assets/Scripts/City/ChunkStreamer.cs`
