# 010 - 010. Far skyline + fog + LOD/occlusion setup

## Goal
Low-detail far skyline, fog hiding pop-in, LOD groups, occlusion culling, GPU instancing, baked lighting.

## Acceptance Test
Build passes, tests pass; screenshot of skyline; frame time and memory logged.

## Size / Performance Limit
30 FPS; draw calls under 150 in slice.

## Files Likely to Change
- `game/Assets/Scripts/Streaming/FarSkyline.cs`
- `game/Assets/Scenes/Slice.unity`
- `game/Assets/Settings/URP-Low.asset`
