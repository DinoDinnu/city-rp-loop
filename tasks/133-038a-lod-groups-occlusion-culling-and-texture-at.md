# 133 - 038a. LOD groups, occlusion culling, and texture atlas setup

## Goal
Implement LOD groups for key meshes (streets, vehicles, NPCs, shop fronts), enable occlusion culling in URP, and create texture atlases for props and UI to reduce draw calls and texture memory.

## Acceptance Test
Build passes; Profiler shows reduced draw calls and texture memory; LOD transitions visible in Scene view; occlusion culling active in Frame Debugger; APK size logged with delta vs previous build.

## Size / Performance Limit
30 FPS on low-end; memory <1.5 GB; APK <200 MB; <=12 files changed.

## Files Likely to Change
- `game/Assets/Scripts/Gfx/Optimization.cs`
- `game/Assets/Settings/URPMobile.asset`
- `game/Assets/Art/Atlases/PropsAtlas.png`
- `game/Assets/Art/Atlases/UIAtlas.png`
