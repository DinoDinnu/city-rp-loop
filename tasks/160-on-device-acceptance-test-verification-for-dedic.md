# 160 - On-device acceptance test verification for dedicated enter/exit prompt

## Goal
Run the game on a low-end Android device to verify: prompt tap enters/exits vehicle, simultaneous steering touch does not trigger enter/exit, capture screenshot of prompt, log frame time and APK size.

## Acceptance Test
Device test completed; screenshot saved; frame time (ms) and APK size (MB) logged; all criteria met.

## Size / Performance Limit
No code changes; verification only.

## Files Likely to Change
- `game/Assets/Scripts/Vehicles/VehicleEnterExit.cs`
- `game/Assets/Scripts/UI/EnterExitPromptButton.cs`
