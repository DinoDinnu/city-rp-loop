# 112 - 027b. HUDEditor.cs drag/resize/rotate/opacity UI

## Goal
Add the in-game HUD editor panel with drag, resize, rotate, and opacity controls for each HUD element; layout selector dropdown; reset to default button; save current layout as a custom preset (up to 3 slots).

## Acceptance Test
Build passes; manual test on device: can drag/resize/rotate each HUD element, change opacity, switch layouts, reset, and save to custom slot 1-3; changes persist across scene reload.

## Size / Performance Limit
<= 6 files changed; editor UI memory < 5 MB.

## Files Likely to Change
- `game/Assets/Scripts/UI/HUDEditor.cs`
- `game/Assets/Scripts/UI/HUDLayoutData.cs`
- `game/Assets/Scripts/UI/HUDPresetLibrary.cs`
- `game/Assets/Scripts/UI/HUD.cs`
