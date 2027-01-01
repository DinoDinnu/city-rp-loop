# 131 - 036b. Verify docks/beach build and log performance

## Goal
Run a full Android build, capture screenshots of docks and beach districts, and log APK size, memory usage, and frame time to confirm 30 FPS target.

## Acceptance Test
Build succeeds; screenshots saved for both districts; log shows APK size, peak memory <=1.5 GB, frame time <=33 ms (30 FPS) on low-end device.

## Size / Performance Limit
No new assets; logging only.

## Files Likely to Change
- `game/Assets/Editor/BuildLogger.cs`
- `game/Assets/Scripts/City/DocksBeachBuilder.cs`
