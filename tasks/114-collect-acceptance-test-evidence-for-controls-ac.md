# 114 - Collect acceptance-test evidence for Controls + Accessibility options

## Goal
Capture screenshot of the Controls and Accessibility options panels, and log frame time, memory usage, and APK size from an Android build on a low-end device.

## Acceptance Test
Screenshot of both panels attached; build log shows frame time ≤33ms, memory ≤1.5GB, APK size ≤200MB.

## Size / Performance Limit
No code changes; only build and capture.

## Files Likely to Change
- `game/Assets/Scripts/UI/ControlsOptions.cs`
- `game/Assets/Scripts/UI/AccessibilityOptions.cs`
- `game/Assets/Editor/BuildLogger.cs`
