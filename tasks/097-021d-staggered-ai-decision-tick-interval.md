# 097 - 021d. Staggered AI decision tick interval

## Goal
Add a configurable decision tick interval to UtilityAI (or its caller) so NPC AI updates are staggered and stay under 2 ms/frame average.

## Acceptance Test
Profiler shows AI update cost <2 ms/frame with 30 nearby NPCs; tick interval adjustable in Inspector; no frame hitches.

## Size / Performance Limit
Minimal change to UtilityAI.cs or NPCManager; no new allocations per tick.

## Files Likely to Change
- `game/Assets/Scripts/NPC/UtilityAI.cs`
- `game/Assets/Scripts/NPC/NPCManager.cs`
