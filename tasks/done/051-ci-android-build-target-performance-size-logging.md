# 051 - CI Android build target + performance/size logging

## Goal
Ensure CI passes -buildTarget Android explicitly (do not rely on m_activeBuildTarget: 12) and logs APK size, frame time, and memory as required by the acceptance test.

## Acceptance Test
CI log shows explicit Android build target, printed APK size in MB, average frame time, and peak memory; build succeeds; no files outside game/ touched.

## Size / Performance Limit
<=4 files changed; logging only, no runtime cost; APK under 50 MB.

## Files Likely to Change
- `game/Assets/Scripts/Editor/BuildValidation.cs`
- `game/Assets/Scripts/Core/ScreenshotHarness.cs`
