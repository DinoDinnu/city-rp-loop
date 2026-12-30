# 007 - 007. Vertical slice integration: one district playable

## Goal
Integrate district, streaming, player controls, car, 10 NPCs into one playable slice proven on a low-end phone.

## Acceptance Test
Build passes, tests pass; on-device gameplay screenshot; frame time and memory logged on low-end phone.

## Size / Performance Limit
30 FPS; memory under 1 GB; base under 200 MB.

## Files Likely to Change
- `game/Assets/Scenes/Slice.unity`
- `game/Assets/Scripts/Core/GameBootstrap.cs`
