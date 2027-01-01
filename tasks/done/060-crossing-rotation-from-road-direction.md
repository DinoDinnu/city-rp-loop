# 060 - Crossing rotation from road direction

## Goal
Expose crossing orientation computed from the road segment direction instead of a fixed 0-degree rotation, so crossings align with their roads.

## Acceptance Test
Build passes; unit test or inspector check confirms crossing rotation matches road direction angle; screenshot shows aligned crossings; no frame time regression.

## Size / Performance Limit
<=2 files; pure math change, no size impact.

## Files Likely to Change
- `game/Assets/Scripts/City/RoadNetwork.cs`
- `game/Assets/Scripts/City/MapGenerator.cs`
