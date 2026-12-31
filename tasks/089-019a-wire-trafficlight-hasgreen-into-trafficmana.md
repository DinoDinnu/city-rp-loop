# 089 - 019a. Wire TrafficLight.HasGreen into TrafficManager and car AI

## Goal
Make AI traffic cars respect traffic light states (stop at red/yellow, go on green) by integrating TrafficLight.HasGreen into TrafficManager and car decision logic.

## Acceptance Test
Build passes; in a test intersection with 20 traffic cars, vehicles stop at red/yellow and proceed on green; no compile errors; frame time, memory, and APK size logged.

## Size / Performance Limit
30 FPS with 20 traffic cars; <=5 files changed.

## Files Likely to Change
- `game/Assets/Scripts/Traffic/TrafficManager.cs`
- `game/Assets/Scripts/Traffic/TrafficLight.cs`
- `game/Assets/Scripts/Vehicles/CarController.cs`
- `game/Assets/Scripts/Vehicles/AITrafficController.cs`
