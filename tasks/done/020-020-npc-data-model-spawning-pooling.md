# 020 - 020. NPC data model + spawning + pooling

## Goal
Player Systems 6: NPC data (name, age, job, home, workplace, personality, needs, mood, schedule, memory, relationship), pool of max 30 full-sim near player, far cheap schedule sim, staggered updates.

## Acceptance Test
Build passes, tests pass, screenshot of street crowd; 30 FPS with 30 NPCs; memory, APK logged.

## Size / Performance Limit
Max 30 full-AI NPCs; 30 FPS; <=12 files.

## Files Likely to Change
- `game/Assets/Scripts/NPC/NPCData.cs`
- `game/Assets/Scripts/NPC/NPCSpawner.cs`
- `game/Assets/Scripts/NPC/NPCPool.cs`
