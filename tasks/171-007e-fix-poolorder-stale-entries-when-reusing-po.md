# 171 - 007e. Fix _poolOrder stale entries when reusing pooled chunks

## Goal
Update ChunkAddressables.GetOrLoadChunk to remove the chunk key from _poolOrder when a pooled chunk is reused, preventing duplicate/stale entries in the LRU queue.

## Acceptance Test
Build passes; debug log shows _poolOrder count matches actual pooled chunks; no duplicate keys in queue after repeated load/unload cycles.

## Size / Performance Limit
Memory <1.5 GB; 30 FPS; <=2 files changed.

## Files Likely to Change
- `game/Assets/Scripts/City/ChunkAddressables.cs`
