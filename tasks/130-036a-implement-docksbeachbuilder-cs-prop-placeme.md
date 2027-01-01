# 130 - 036a. Implement DocksBeachBuilder.cs prop placement

## Goal
Implement the DocksBeachBuilder to procedurally place dock and beach props in their respective districts using the DistrictDefs prop definitions.

## Acceptance Test
Build passes; docks district shows cranes, containers, warehouses; beach district shows umbrellas, stalls, lifeguard towers; 30 FPS on low-end device; memory within budget.

## Size / Performance Limit
Assets in PAD packs; <=8 files changed; APK size impact <5 MB.

## Files Likely to Change
- `game/Assets/Scripts/City/DocksBeachBuilder.cs`
- `game/Assets/Scripts/City/DistrictDefs.cs`
