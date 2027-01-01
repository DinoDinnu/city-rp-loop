# 058 - Road/sidewalk mesh generation from RoadNetwork

## Goal
Spawn low-poly visual road, sidewalk, and crossing geometry from RoadNetwork data so generated roads are visible in screenshots; use a single shared material/atlas and combined meshes to keep draw calls and size minimal.

## Acceptance Test
Build passes; screenshot shows visible roads with sidewalks and crossings; frame time, memory, and APK size logged; geometry generation adds <1 s and stays within 30 FPS on target device.

## Size / Performance Limit
<=4 files; combined meshes, one material; no new textures beyond existing atlas; log size impact.

## Files Likely to Change
- `game/Assets/Scripts/City/RoadMeshBuilder.cs`
- `game/Assets/Scripts/City/MapGenerator.cs`
