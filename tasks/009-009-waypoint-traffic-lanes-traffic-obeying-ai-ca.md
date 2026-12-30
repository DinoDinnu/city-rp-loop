# 009 - 009. Waypoint traffic lanes + traffic-obeying AI cars

## Goal
Traffic cars follow waypoint lanes and stop at red lights; pooled.

## Acceptance Test
Build passes, tests pass; screenshot of cars at a light; frame time and memory logged.

## Size / Performance Limit
Max 20 active traffic cars; 30 FPS; pooled, no per-frame allocs.

## Files Likely to Change
- `game/Assets/Scripts/Traffic/TrafficLane.cs`
- `game/Assets/Scripts/Traffic/TrafficCar.cs`
- `game/Assets/Scripts/Traffic/Pool.cs`
