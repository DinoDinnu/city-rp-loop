# 116 - Cache Camera.main in TouchInput

## Goal
Store a reference to Camera.main in TouchInput.OnEnable and reuse it in ApplyLook to avoid querying Camera.main every frame.

## Acceptance Test
Profiler shows zero Camera.main allocations per frame during look input; frame time unchanged or improved.

## Size / Performance Limit
Single file change; no runtime allocations.

## Files Likely to Change
- `game/Assets/Scripts/Input/TouchInput.cs`
