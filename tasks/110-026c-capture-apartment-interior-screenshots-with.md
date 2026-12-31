# 110 - 026c. Capture apartment interior screenshots with HUD stats

## Goal
Take screenshots of the apartment interior showing the HUD stats (health, hunger, energy, money) visible for the acceptance test evidence.

## Acceptance Test
In Play mode, enter the apartment; ensure HUD is visible with stats; capture at least two screenshots (one showing bed interaction prompt, one showing fridge interaction prompt) and save to a known location.

## Size / Performance Limit
Screenshots only; no runtime cost.

## Files Likely to Change
- `game/Assets/Editor/ScreenshotCapture.cs`
- `game/Assets/Scenes/Interior_Apartment.unity`
