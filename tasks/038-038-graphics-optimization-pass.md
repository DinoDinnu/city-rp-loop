# 038 - 038. Graphics optimization pass

## Goal
LOD, occlusion culling, texture atlases, instancing, low-res textures, fog pop-in hiding, URP mobile profile tuning; detail only near player (nearby streets, player vehicle, NPC faces in talk, shop fronts).

## Acceptance Test
Build passes, tests pass, before/after screenshots; 30 FPS on low-end, memory <1.5 GB, APK logged with size delta.

## Size / Performance Limit
30 FPS low-end; APK <200 MB; <=12 files.

## Files Likely to Change
- `game/Assets/Scripts/Gfx/Optimization.cs`
- `game/Assets/Settings/URPMobile.asset`
