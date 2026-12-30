# 006 - 006. NPC wander prototype (10 NPCs)

## Goal
10 simple wandering NPCs in the district using NavMesh, pooled.

## Acceptance Test
Build passes, tests pass; screenshot of NPCs walking; frame time and memory logged.

## Size / Performance Limit
30 FPS with 10 NPCs; pooled, no per-frame allocs.

## Files Likely to Change
- `game/Assets/Scripts/NPC/NPCWander.cs`
- `game/Assets/Scripts/NPC/Pool.cs`
