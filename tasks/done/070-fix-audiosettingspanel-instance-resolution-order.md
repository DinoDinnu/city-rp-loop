# 070 - Fix AudioSettingsPanel instance resolution order

## Goal
Ensure AudioSettingsPanel resolves AudioSettings.Instance in Start (or lazily) instead of Awake to avoid silent failure when panel Awake runs before AudioSettings Awake.

## Acceptance Test
Build passes; AudioSettingsPanel correctly wires sliders regardless of script execution order; no null reference errors in logs.

## Size / Performance Limit
<=2 files changed; no runtime overhead.

## Files Likely to Change
- `game/Assets/Scripts/UI/AudioSettingsPanel.cs`
