# 165 - Add dominant-axis tie-break for balanced 4-way intersections

## Goal
When a crossing has equal N/S and E/W incident segments (producing a 45° resultant), pick a dominant axis (e.g., prefer the axis with longer total segment length or first segment) so crossings align with a road instead of sitting diagonal.

## Acceptance Test
Build passes; unit test or inspector check shows 4-way intersections align with one of the road axes (0°, 90°, 180°, 270°) rather than 45°; screenshot confirms aligned crossings.

## Size / Performance Limit
<=2 files; pure math change, no size impact.

## Files Likely to Change
- `game/Assets/Scripts/City/MapGenerator.cs`
- `game/Assets/Scripts/City/RoadNetwork.cs`
