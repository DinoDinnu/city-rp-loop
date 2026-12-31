# 091 - 019c. Verify traffic light materials use _BaseColor shader property

## Goal
Confirm all assigned traffic light materials use a URP-compatible shader (e.g., URP Lit or Standard) with _BaseColor property so MaterialPropertyBlock color changes apply correctly.

## Acceptance Test
Materials inspected in Unity Editor; all traffic light renderers use shaders exposing _BaseColor; no pink/missing shader warnings at runtime; color changes visible when TrafficLight state changes.

## Size / Performance Limit
No runtime performance impact; verification only.

## Files Likely to Change
- `game/Assets/Materials/TrafficLightMaterials.mat`
- `game/Assets/Scripts/Traffic/TrafficLight.cs`
