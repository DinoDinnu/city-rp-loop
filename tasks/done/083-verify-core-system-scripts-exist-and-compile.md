# 083 - Verify core system scripts exist and compile

## Goal
Ensure Wallet, PlayerStats, JobManager, AudioSettings, SaveLoad, CameraFollow, TouchInput, VehicleEnterExit, and NPCSpeechStub scripts exist in the project so the vertical slice builds without compile errors.

## Acceptance Test
Unity Editor compiles with zero errors; all nine script classes are found under game/Assets/Scripts/ with correct namespaces and MonoBehaviour inheritance where needed.

## Size / Performance Limit
No runtime cost; compile-time check only. <=3 files touched.

## Files Likely to Change
- `game/Assets/Scripts/Core/Wallet.cs`
- `game/Assets/Scripts/Core/PlayerStats.cs`
- `game/Assets/Scripts/Core/JobManager.cs`
- `game/Assets/Scripts/Audio/AudioSettings.cs`
- `game/Assets/Scripts/Save/SaveLoad.cs`
- `game/Assets/Scripts/Camera/CameraFollow.cs`
- `game/Assets/Scripts/Input/TouchInput.cs`
- `game/Assets/Scripts/Vehicle/VehicleEnterExit.cs`
- `game/Assets/Scripts/NPC/NPCSpeechStub.cs`
