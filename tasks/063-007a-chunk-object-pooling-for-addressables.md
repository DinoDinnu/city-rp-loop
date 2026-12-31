# 063 - 007a. Chunk object pooling for Addressables

## Goal
Add object pooling for chunk roots/prefabs so loaded chunks are reused instead of destroyed and reloaded, reducing GC pressure and load hitches.

## Acceptance Test
Build passes; memory stays <1.5 GB while streaming across boundaries repeatedly; profiler shows pooled chunk roots reused (no new allocations for same chunk key).

## Size / Performance Limit
Memory <1.5 GB; 30 FPS; <=12 files changed.

## Files Likely to Change
- `game/Assets/Scripts/City/ChunkStreamer.cs`
- `game/Assets/Scripts/City/ChunkAddressables.cs`
