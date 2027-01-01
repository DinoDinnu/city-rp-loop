# 129 - 035c. Replace CreatePrimitive cubes with pooled low-poly prefabs

## Goal
Replace GameObject.CreatePrimitive cube usage in BazaarBuilder (and any district builders) with pooled low-poly prefabs to avoid runtime allocation spikes on cheap Android phones.

## Acceptance Test
Build passes; profiler shows zero GC allocations from primitive creation during district build; frame time stable; memory logged within 1.5 GB limit.

## Size / Performance Limit
Prefabs <=200 KB total; <=4 files changed.

## Files Likely to Change
- `game/Assets/Scripts/City/BazaarBuilder.cs`
- `game/Assets/Scripts/City/DowntownBuilder.cs`
- `game/Assets/Scripts/City/ResidentialBuilder.cs`
- `game/Assets/Prefabs/Props/Stall_LowPoly.prefab`
