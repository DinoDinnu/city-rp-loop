# 164 - Verify crossing prefab zero-rotation axis alignment

## Goal
Confirm the crossing prefab's zero-rotation axis is +Y (forward) so Mathf.Atan2(sumDir.x, sumDir.y) aligns correctly; if the mesh zero is +X (right), apply a 90° offset in the rotation calculation.

## Acceptance Test
Build passes; inspector check shows crossing meshes aligned with road direction at various intersection angles; no diagonal misalignment at T-junctions or straight roads.

## Size / Performance Limit
<=2 files; pure math/prefab check, no size impact.

## Files Likely to Change
- `game/Assets/Scripts/City/MapGenerator.cs`
- `game/Assets/Prefabs/Crossing.prefab`
