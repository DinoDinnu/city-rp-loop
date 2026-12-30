# 001 - 001. Bootstrap Unity URP Android project

## Goal
Create Unity project 'Mobile RP' with URP, Android build settings, App Bundle output, Low/Medium quality tiers, 30 FPS target, CI build, editor test runner, and screenshot harness.

## Acceptance Test
CI build passes producing .aab; editor tests pass; screenshot harness captures a frame; frame time and memory logged.

## Size / Performance Limit
Empty project base under 50 MB; 30 FPS target on test device; memory under 300 MB.

## Files Likely to Change
- `game/ProjectSettings/QualitySettings.asset`
- `game/Assets/Settings/URP-Low.asset`
- `game/Assets/Settings/URP-Medium.asset`
- `game/Assets/Scripts/Core/ScreenshotHarness.cs`
- `game/ci/build.sh`
