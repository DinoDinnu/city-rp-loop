# 178 - 009c. SettingsMenu backdrop listener cleanup improvement

## Goal
Store the backdrop button listener delegate and remove only that specific listener in OnDestroy instead of using RemoveAllListeners, to avoid clearing listeners added by other systems.

## Acceptance Test
Build passes; SettingsMenu opens/closes via backdrop button; OnDestroy removes only the stored backdrop listener; no errors in log; other button listeners on backdropButton (if any) remain intact.

## Size / Performance Limit
<=2 files changed; APK size impact <0.1 MB.

## Files Likely to Change
- `game/Assets/Scripts/UI/SettingsMenu.cs`
