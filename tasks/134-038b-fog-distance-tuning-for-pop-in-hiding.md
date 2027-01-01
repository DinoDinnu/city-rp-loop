# 134 - 038b. Fog distance tuning for pop-in hiding

## Goal
Configure exponential fog in URP mobile profile with distance/density tuned per quality preset (Low/Medium) so far chunk transitions and LOD pops are masked without hurting near-field clarity.

## Acceptance Test
Build passes; fog parameters exposed in Optimization.cs and URPMobile.asset; visual comparison screenshots show pop-in hidden at chunk boundaries; frame time and memory logged on low-end device.

## Size / Performance Limit
30 FPS on low-end; memory <1.5 GB; APK <200 MB; <=12 files changed.

## Files Likely to Change
- `game/Assets/Scripts/Gfx/Optimization.cs`
- `game/Assets/Settings/URPMobile.asset`
- `game/Assets/Scenes/CityChunk.unity`
