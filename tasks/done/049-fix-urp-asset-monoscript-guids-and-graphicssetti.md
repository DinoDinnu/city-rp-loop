# 049 - Fix URP asset MonoScript GUIDs and GraphicsSettings pipeline assignment

## Goal
Verify in Editor that URPMobile.asset and URPMobileRenderer.asset resolve their MonoScript references (no Missing Script) and that GraphicsSettings.asset assigns URPMobile as the active render pipeline; re-export/repair via Editor API if any GUID is wrong.

## Acceptance Test
Editor validation script reports no Missing Script on either URP asset; GraphicsSettings.mCustomRenderPipeline points to URPMobile asset; project opens without pipeline warnings; screenshot harness still captures; size impact logged.

## Size / Performance Limit
<=6 files changed; no runtime cost; APK size unchanged (log before/after).

## Files Likely to Change
- `game/Assets/Settings/URPMobile.asset`
- `game/Assets/Settings/URPMobileRenderer.asset`
- `game/ProjectSettings/GraphicsSettings.asset`
- `game/Assets/Scripts/Core/Bootstrap.cs`
