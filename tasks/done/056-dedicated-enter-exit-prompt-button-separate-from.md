# 056 - Dedicated enter/exit prompt button separate from steering area

## Goal
Replace proximity-tap enter/exit with a dedicated on-screen prompt button that appears near the car, so the enter/exit tap never conflicts with the touch-steering area. Button hides while driving is active and repositions via existing HUD anchors.

## Acceptance Test
Build passes; on device, tapping the prompt button enters/exits the car while touching the steering area simultaneously does not trigger enter/exit; screenshot of prompt shown; frame time and APK logged.

## Size / Performance Limit
<=3 files changed; APK +<0.5 MB; button uses existing UI atlas texture.

## Files Likely to Change
- `game/Assets/Scripts/Vehicles/VehicleEnterExit.cs`
- `game/Assets/Scripts/UI/EnterExitPromptButton.cs`
