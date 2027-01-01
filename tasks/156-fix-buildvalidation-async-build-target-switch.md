# 156 - Fix BuildValidation async build target switch

## Goal
Ensure BuildValidation.PerformBuild awaits SwitchActiveBuildTargetAsync or sets activeBuildTarget synchronously before BuildPlayer runs so the target switch completes.

## Acceptance Test
CI log shows Android build target set and build succeeds without target-switch race; no files outside game/ touched.

## Size / Performance Limit
<=2 files changed; editor-only change; no runtime cost.

## Files Likely to Change
- `game/Assets/Scripts/Editor/BuildValidation.cs`
