# 132 - 037b. Implement HighwayBuilder.cs for highway ring and outskirts prop spawning

## Goal
Create HighwayBuilder.cs that reads DistrictDefs highway/outskirts prop enums and spawns those props in their respective districts using Addressables and chunk streaming.

## Acceptance Test
Build passes; HighwayBuilder spawns highway ring props (guardrails, signs, lamps, barriers) and outskirts props (farmland, warehouses, powerlines, billboards) in correct districts; 30 FPS on low-end device; memory within 1.5 GB; APK size impact logged.

## Size / Performance Limit
<= 8 files changed; new code under 300 lines; props use pooled low-poly prefabs with ASTC textures; async Addressables loading; no frame spikes > 16ms during spawn.

## Files Likely to Change
- `game/Assets/Scripts/City/HighwayBuilder.cs`
- `game/Assets/Scripts/City/DistrictDefs.cs`
- `game/Assets/Scripts/City/ChunkStreamer.cs`
- `game/Assets/AddressableAssets/Props/Highway`
- `game/Assets/AddressableAssets/Props/Outskirts`
