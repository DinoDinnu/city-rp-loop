# 044 - 044. Ads + Vote for multiplayer button

## Goal
Player Systems 15: image-only AdMob ads, visible X from first frame, calm moments only, max one per session, game paused during ad; 'Vote for multiplayer' button with persisted counter; no networking built.

## Acceptance Test
Build passes, tests pass, screenshot of ad + vote button; frame time, memory, AAB size logged.

## Size / Performance Limit
AAB <200 MB base; <=12 files.

## Files Likely to Change
- `game/Assets/Scripts/Ads/AdManager.cs`
- `game/Assets/Scripts/UI/VoteButton.cs`
