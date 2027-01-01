# 163 - Guard RoadMeshBuilder.Build against double execution

## Goal
Prevent Build() from running twice when MapGenerator calls it explicitly after AddComponent. Either set buildOnStart=false or add a guard flag.

## Acceptance Test
Build passes; RoadMeshBuilder.Build runs exactly once during map generation; no duplicate mesh generation.

## Size / Performance Limit
<=1 file; trivial boolean flag or inspector default change.

## Files Likely to Change
- `game/Assets/Scripts/City/RoadMeshBuilder.cs`
