# 184 - Run AAB build on low-end Android device and verify day/night cycle + 30 FPS

## Goal
Build the Android App Bundle, install on a 2-4 GB RAM Android device, run the game, confirm day/night transition is visible, verify 30 FPS sustained, and ensure no URP pipeline errors or crashes. Log frame time, memory usage, and AAB size.

## Acceptance Test
AAB builds successfully, installs on target device, runs at >=30 FPS, day/night transition observed, no crashes or URP errors. Build metrics (frame time, memory, AAB size) recorded and within limits (AAB <200 MB base, runtime memory <1.5 GB).

## Size / Performance Limit
AAB base size <200 MB; runtime memory <1.5 GB; 30 FPS on 2-4 GB RAM device

## Files Likely to Change
- `game/Assets/Editor/AndroidBuildValidator.cs`
- `game/Builds/MobileRP.aab`
