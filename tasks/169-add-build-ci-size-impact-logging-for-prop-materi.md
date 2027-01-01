# 169 - Add build/CI size impact logging for prop material change

## Goal
Log the APK size impact in the build/CI step as required by the acceptance test (expected negligible, ~0 KB).

## Acceptance Test
CI/build output includes a line reporting APK size delta for the prop material change; value logged as ~0 KB.

## Size / Performance Limit
CI script change only; no runtime cost.

## Files Likely to Change
- `.github/workflows/build.yml`
- `game/Assets/Editor/BuildSizeLogger.cs`
