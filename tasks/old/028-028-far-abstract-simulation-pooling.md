# 028 - 028. Far abstract simulation + pooling

## Goal
Far NPCs simulated cheaply on schedule; appear believably when player nears; object pooling.

## Acceptance Test
Build passes, tests pass; screenshot of NPC appearing near player; frame time and memory logged.

## Size / Performance Limit
Hundreds of far NPCs under 5 ms/frame; memory under 1.5 GB.

## Files Likely to Change
- `game/Assets/Scripts/NPC/FarSim.cs`
- `game/Assets/Scripts/NPC/Pool.cs`
