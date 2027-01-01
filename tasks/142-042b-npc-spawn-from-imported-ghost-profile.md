# 142 - 042b. NPC spawn from imported ghost profile

## Goal
Create GhostNPCSpawner that reads an imported GhostProfile and spawns an NPC with matching job, home district, outfit, reputation, and relationship values; integrate with NPCPool and schedule system.

## Acceptance Test
Build passes; import a friend code, verify NPC appears in correct district with correct outfit and job, reputation affects police/shop prices, relationship value set toward player; frame time <2 ms on spawn, memory <5 MB extra.

## Size / Performance Limit
<10 KB added code; spawn cost <2 ms frame time, <5 MB memory.

## Files Likely to Change
- `game/Assets/Scripts/Ghost/GhostNPCSpawner.cs`
- `game/Assets/Scripts/NPC/NPCSpawner.cs`
- `game/Assets/Scripts/NPC/NPCDataFactory.cs`
- `game/Assets/Scripts/Ghost/GhostImportExport.cs`
