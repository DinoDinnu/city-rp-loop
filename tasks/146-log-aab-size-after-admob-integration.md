# 146 - Log AAB size after AdMob integration

## Goal
Build Android App Bundle and log AAB size to verify base stays under 200 MB.

## Acceptance Test
AAB built successfully; size logged and confirmed < 200 MB; frame time and memory logged on low-end device.

## Size / Performance Limit
AAB < 200 MB base.

## Files Likely to Change
- `game/Assets/Editor/BuildLogger.cs`
- `game/Assets/Scripts/Ads/AdManager.cs`
