# 139 - 041a. Verify switch-expression C# language version compatibility

## Goal
Ensure the switch-expression syntax used in ClipOptions.cs compiles under the project's configured C# language version (likely C# 8.0+). If not, refactor to compatible syntax.

## Acceptance Test
Build passes on the CI/Android target with no CS8124 or similar switch-expression errors. Log the C# language version used.

## Size / Performance Limit
<=2 files changed. No runtime overhead.

## Files Likely to Change
- `game/Assets/Scripts/Recording/ClipOptions.cs`
- `game/Assets/csc.rsp`
