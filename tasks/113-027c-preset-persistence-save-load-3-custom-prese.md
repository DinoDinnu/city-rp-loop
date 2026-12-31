# 113 - 027c. Preset persistence save/load (3 custom presets)

## Goal
Persist up to 3 custom HUD presets to PlayerPrefs/JSON; load them on game start; expose them in the layout selector alongside built-ins.

## Acceptance Test
Build passes; unit test saves a custom preset, restarts the game, and verifies the preset appears in the selector and applies correctly; no data loss after app kill.

## Size / Performance Limit
<= 3 files changed; storage < 10 KB.

## Files Likely to Change
- `game/Assets/Scripts/UI/HUDPresetLibrary.cs`
- `game/Assets/Scripts/UI/HUDLayoutData.cs`
- `game/Assets/Scripts/UI/HUD.cs`
