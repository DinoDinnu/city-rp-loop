# 111 - 027a. HUD.cs runtime preset application

## Goal
Implement HUD.cs to read the serializable layout/preset data and apply it at runtime (minimap, health, hunger, energy, money, wanted toggles; layout positions, scales, rotations, opacity).

## Acceptance Test
Build passes; unit test verifies applying each built-in preset (Classic, Minimal, Left-hand, Right-hand, Large buttons) updates all HUD element transforms and visibility correctly; frame time < 2 ms on low-end device.

## Size / Performance Limit
<= 5 files changed; no APK size increase > 100 KB.

## Files Likely to Change
- `game/Assets/Scripts/UI/HUD.cs`
- `game/Assets/Scripts/UI/HUDLayoutData.cs`
- `game/Assets/Scripts/UI/HUDPresetLibrary.cs`
