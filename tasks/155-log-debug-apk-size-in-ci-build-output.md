# 155 - Log debug APK size in CI/build output

## Goal
Add a post-build step or script that logs the generated debug APK file size to the console/build output so it's visible in CI logs.

## Acceptance Test
After a debug Android build completes, the APK size in MB is printed to the Unity console and appears in CI logs.

## Size / Performance Limit
1-2 editor script files; no runtime cost.

## Files Likely to Change
- `game/Assets/Scripts/Editor/BuildSizeLogger.cs`
- `game/Assets/Scripts/Editor/BuildValidation.cs`
