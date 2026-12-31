# 106 - Verify compilation dependencies for TaxiJob

## Goal
Ensure Wallet.Instance, Wallet.Add(int), CarController.IsDriven, NPCSpeechStub.Say(string), TMPro/TextMeshPro package, 'Player' tag, and URP shader 'Universal Render Pipeline/Unlit' exist so the project compiles without errors.

## Acceptance Test
Open the Unity project, attempt a script compilation (Ctrl+R). No compile errors related to missing types, methods, tags, or shaders. Log any missing items and fix or stub them.

## Size / Performance Limit
No new assets; only verification and minimal stubs if needed. Keep changes under 5 files.

## Files Likely to Change
- `game/Assets/Scripts/Jobs/TaxiJob.cs`
- `game/Assets/Scripts/Jobs/JobManager.cs`
- `game/Assets/Scripts/Vehicles/CarController.cs`
- `game/Assets/Scripts/Economy/Wallet.cs`
- `game/Assets/Scripts/NPC/NPCSpeechStub.cs`
