# 124 - 034a. ResidentialBuilder implementation

## Goal
Create ResidentialBuilder.cs to procedurally place residential props (House, ApartmentBlock, BoundaryWall, Tree, StreetLight, InteriorMarker) and alleys with small interior markers/scenes using the DistrictDefs definitions.

## Acceptance Test
Build passes, ResidentialBuilder compiles, residential district generates with props and alleys in MapGenerator, interior markers reference valid interior scenes.

## Size / Performance Limit
APK +<10 MB or moved to PAD; <=5 files changed.

## Files Likely to Change
- `game/Assets/Scripts/City/ResidentialBuilder.cs`
- `game/Assets/Scripts/City/MapGenerator.cs`
- `game/Assets/Scenes/Interiors/ResidentialInterior.unity`
