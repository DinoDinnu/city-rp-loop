# 021 - 021. NPC utility AI + behavior trees

## Goal
Player Systems 6: utility-AI decisions + behavior trees; actions walk, sit, work, shop, talk, eat, drive, flee, call police, fight, complain, laugh, gossip; schedules driven by time-of-day.

## Acceptance Test
Build passes, tests pass, screenshots of NPC actions; 30 FPS, memory, APK logged.

## Size / Performance Limit
Staggered AI <2 ms/frame avg; <=12 files.

## Files Likely to Change
- `game/Assets/Scripts/NPC/UtilityAI.cs`
- `game/Assets/Scripts/NPC/BehaviorTree.cs`
- `game/Assets/Scripts/NPC/NPCActions.cs`
