# 118 - 029c. JailHospital.cs - fines, jail, and hospital loops

## Goal
Implement JailHospital.cs for fines payment, jail sequence (timer, minigame or skip), and hospital sequence (revive, cost). Integrate with WantedSystem so arrest leads to jail or fine choice.

## Acceptance Test
Build passes; arrest offers pay fine or go to jail; jail timer counts down and releases player; hospital revives player on death; 30 FPS; memory and APK logged.

## Size / Performance Limit
<=12 files changed; simple UI flows; no heavy assets.

## Files Likely to Change
- `game/Assets/Scripts/Crime/JailHospital.cs`
- `game/Assets/Scripts/Crime/WantedSystem.cs`
- `game/Assets/Scripts/UI/JailHospitalUI.cs`
