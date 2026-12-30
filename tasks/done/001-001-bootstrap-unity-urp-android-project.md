# 001 - 001. Bootstrap Unity URP Android project

## Goal
Create Unity URP project 'Mobile RP', Android build settings, URP mobile asset (Low default, Medium), ASTC, fog, 30 FPS cap, CI build + editor tests + screenshot harness.

## Acceptance Test
CI build passes producing debug APK; editor tests pass; screenshot harness captures blank scene; frame time, memory and APK size logged.

## Size / Performance Limit
Empty scene >=30 FPS low-end profile; memory well under 1.5 GB; APK under 50 MB; <=12 files.

## Files Likely to Change
- `game/ProjectSettings/ProjectSettings.asset`
- `game/Assets/Settings/URPMobile.asset`
- `game/Assets/Scripts/Core/Bootstrap.cs`
- `game/Assets/Scripts/Core/ScreenshotHarness.cs`
