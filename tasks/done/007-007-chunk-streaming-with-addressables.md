# 007 - 007. Chunk streaming with Addressables

## Goal
Player Systems 2: additive scene chunks, async load, configurable radius, far low-detail skyline, pooling of chunk objects.

## Acceptance Test
Build passes, tests pass, screenshot across chunk boundary; frame time, memory, APK logged.

## Size / Performance Limit
Memory <1.5 GB while streaming; 30 FPS; <=12 files.

## Files Likely to Change
- `game/Assets/Scripts/City/ChunkStreamer.cs`
- `game/Assets/Scripts/City/ChunkAddressables.cs`
