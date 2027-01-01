# 170 - 007d. Wire ChunkStreamer to release pooled chunks on unload

## Goal
Modify ChunkStreamer.cs to call ChunkAddressables.ReleasePooledChunk (or UnloadChunk) when chunks go out of streaming radius, so the object pool is actively drained during streaming instead of leaking references.

## Acceptance Test
Build passes; profiler shows pooled chunk count stays bounded while player moves across district boundaries repeatedly; no memory growth over 5 minutes of streaming.

## Size / Performance Limit
Memory <1.5 GB; 30 FPS; <=3 files changed.

## Files Likely to Change
- `game/Assets/Scripts/City/ChunkStreamer.cs`
- `game/Assets/Scripts/City/ChunkAddressables.cs`
