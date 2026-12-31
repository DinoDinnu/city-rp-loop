# 117 - 029b. PoliceResponse.cs - police NPC response to wanted level

## Goal
Implement PoliceResponse.cs so wanted stars trigger police NPC behavior: spawn/despawn police units near player, pursue, arrest, and clear wanted level on arrest. Use existing NPC pool and behavior tree.

## Acceptance Test
Build passes; at 1-5 stars police NPCs appear and chase player; arrest clears wanted level; 30 FPS on low-end device; memory and APK size logged.

## Size / Performance Limit
<=12 files changed; minimal per-frame cost; reuse NPC pool and behavior tree.

## Files Likely to Change
- `game/Assets/Scripts/Crime/PoliceResponse.cs`
- `game/Assets/Scripts/Crime/WantedSystem.cs`
