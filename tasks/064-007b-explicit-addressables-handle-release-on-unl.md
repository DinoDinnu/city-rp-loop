# 064 - 007b. Explicit Addressables handle release on unload

## Goal
Release Addressables AsyncOperationHandle instances explicitly after UnloadSceneAsync completes to prevent handle leaks.

## Acceptance Test
Build passes; Addressables profiler shows handle count returns to baseline after chunk unload; no handle leak warnings in logs.

## Size / Performance Limit
Memory <1.5 GB; 30 FPS; <=12 files changed.

## Files Likely to Change
- `game/Assets/Scripts/City/ChunkStreamer.cs`
- `game/Assets/Scripts/City/ChunkAddressables.cs`
