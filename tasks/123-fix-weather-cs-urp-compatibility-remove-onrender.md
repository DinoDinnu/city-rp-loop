# 123 - Fix Weather.cs URP compatibility - remove OnRenderImage fallback

## Goal
Remove the built-in pipeline OnRenderImage screen-rain fallback from Weather.cs and ensure rain visuals work via the existing particle system only, which is URP-compatible.

## Acceptance Test
Build passes on URP mobile profile; rain visuals appear via particle system only; no compile errors; 30 FPS maintained in rain on low-end device; APK size and memory logged.

## Size / Performance Limit
<= 2 files changed; no performance regression; rain particle count stays at 800 max.

## Files Likely to Change
- `game/Assets/Scripts/City/Weather.cs`
