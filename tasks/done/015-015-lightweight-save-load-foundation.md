# 015 - 015. Lightweight save/load foundation

## Goal
Player Systems 14 foundation: generic save/load of player state (position, wallet, stats, settings) with autosave, so later systems persist data.

## Acceptance Test
Build passes, tests pass, save/reload test; screenshot of load menu; frame time, memory, APK logged.

## Size / Performance Limit
Save <1 MB; <=12 files.

## Files Likely to Change
- `game/Assets/Scripts/Core/SaveLoad.cs`
