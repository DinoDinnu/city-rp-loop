# 119 - 029d. Reputation system and fine integration

## Goal
Add reputation value tracking (float -100 to 100) that changes with crimes, fines paid, jobs completed, NPC interactions. Integrate: paying fine reduces wanted level faster; high reputation reduces police aggression; low reputation increases it.

## Acceptance Test
Build passes; reputation changes logged in debug; fine payment reduces wanted stars faster; high/low reputation affects police spawn distance/aggression; 30 FPS; memory and APK logged.

## Size / Performance Limit
<=12 files changed; single ReputationManager script; lightweight.

## Files Likely to Change
- `game/Assets/Scripts/Crime/ReputationManager.cs`
- `game/Assets/Scripts/Crime/WantedSystem.cs`
- `game/Assets/Scripts/Crime/PoliceResponse.cs`
