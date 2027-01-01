# 069 - 009b. Settings button hook in main UI

## Goal
Add a settings button to the main HUD/UI that opens/closes the SettingsMenu, making the menu shell reachable from gameplay.

## Acceptance Test
Build passes; tapping the settings button in main UI opens SettingsMenu; tapping close or backdrop closes it; no errors in log.

## Size / Performance Limit
<=4 files changed; APK size impact <0.5 MB.

## Files Likely to Change
- `game/Assets/Scripts/UI/SettingsMenu.cs`
- `game/Assets/Scripts/UI/UISystem.cs`
- `game/Assets/Scripts/UI/HUDController.cs`
