# 076 - Verify Android build succeeds on target device

## Goal
Build the Android App Bundle (AAB) and install/run on a cheap Android phone (2-4 GB RAM) to confirm the day/night cycle works on device.

## Acceptance Test
AAB builds without errors, installs on target device, runs at 30 FPS, and day/night transition is visible. No crashes or URP pipeline errors.

## Size / Performance Limit
AAB size must stay under 200 MB base; runtime memory under 1.5 GB.

## Files Likely to Change
- `game/Assets/Editor/AndroidBuildValidator.cs`
- `game/Builds/MobileRP.aab`
