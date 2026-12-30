# 003 - 003. Chunk streaming with Addressables

## Goal
Split city into chunk scenes loaded additively via Addressables, async, configurable radius, no frame spikes.

## Acceptance Test
Build passes, tests pass; screenshot while crossing chunk border; frame time and memory logged.

## Size / Performance Limit
No spike over 33 ms during load; memory under 1.5 GB.

## Files Likely to Change
- `game/Assets/Scripts/Streaming/ChunkManager.cs`
- `game/Assets/Scripts/Streaming/ChunkLoader.cs`
- `game/Assets/AddressableAssetsData/`
