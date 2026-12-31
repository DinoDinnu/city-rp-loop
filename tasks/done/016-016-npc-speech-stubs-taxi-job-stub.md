# 016 - 016. NPC speech stubs + taxi job stub

## Goal
Vertical-slice prerequisites: 10 NPC capsules with simple speech stubs (subtitles) and a taxi job stub (pickup/drop loop) reusing wallet.

## Acceptance Test
Build passes, tests pass, screenshots of subtitle and fare UI; frame time, memory, APK logged.

## Size / Performance Limit
30 FPS with 10 NPCs; <=12 files.

## Files Likely to Change
- `game/Assets/Scripts/NPC/NPCSpeechStub.cs`
- `game/Assets/Scripts/Jobs/TaxiJobStub.cs`
- `game/Assets/Scripts/Jobs/JobManager.cs`
