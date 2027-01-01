# 153 - Add clean Editor session validation test and APK size logging

## Goal
Create an editor script that runs the URP validation on a clean Editor session (via menu item) and logs APK size before and after validation, satisfying the acceptance test requirement.

## Acceptance Test
Running Tools > MobileRP > Validate URP Assets (Clean Session) produces a log with before/after APK size and validation passes; no missing script warnings.

## Size / Performance Limit
<=2 files changed; editor-only; no runtime cost.

## Files Likely to Change
- `game/Assets/Editor/URPValidationTest.cs`
- `game/Assets/Editor/URPAssetValidator.cs`
