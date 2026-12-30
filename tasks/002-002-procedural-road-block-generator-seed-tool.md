# 002 - 002. Procedural road/block generator (seed tool)

## Goal
Editor script that generates a road grid, blocks and building placements from a seed for one district.

## Acceptance Test
Build passes, tests pass; screenshot shows generated district; frame time and memory logged.

## Size / Performance Limit
Generation under 5 s in editor; district meshes under 30 MB; 30 FPS in generated area.

## Files Likely to Change
- `game/Assets/Tools/CityGenerator.cs`
- `game/Assets/Tools/BlockPlacer.cs`
