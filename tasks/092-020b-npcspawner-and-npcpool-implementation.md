# 092 - 020b. NPCSpawner and NPCPool implementation

## Goal
Implement NPCSpawner.cs and NPCPool.cs to manage max 30 full-sim NPCs near player, far cheap schedule simulation, and staggered AI updates.

## Acceptance Test
Build passes; 30 NPCs spawn around player in a district; far NPCs use schedule sim; AI updates staggered (e.g., 10 per frame); 30 FPS maintained on low-end device; memory and APK size logged.

## Size / Performance Limit
Max 30 full-AI NPCs; 30 FPS; <=12 files changed; APK size increase <5 MB.

## Files Likely to Change
- `game/Assets/Scripts/NPC/NPCSpawner.cs`
- `game/Assets/Scripts/NPC/NPCPool.cs`
- `game/Assets/Scripts/NPC/NPCManager.cs`
