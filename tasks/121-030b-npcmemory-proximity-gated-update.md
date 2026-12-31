# 121 - 030b. NPCMemory proximity-gated update

## Goal
Gate NPCMemory.Update() behind a player-proximity check so distant/offline NPCs skip OverlapSphere and memory decay ticks, respecting the max-30-near-player performance rule.

## Acceptance Test
Build passes; profiler shows NPCMemory.Update() only runs for NPCs within configured radius; frame time, memory, APK size logged.

## Size / Performance Limit
<=3 files changed; no extra per-frame allocations; uses existing distance check from NPCSpawner/pool.

## Files Likely to Change
- `game/Assets/Scripts/NPC/NPCMemory.cs`
- `game/Assets/Scripts/NPC/NPCSpawner.cs`
