# 122 - Verify compilation dependencies for Paramedic/Police jobs

## Goal
Ensure Wallet.Instance, CarController.IsDriven, and WantedSystem.Instance.OnStarsChanged exist so the job scripts compile. Add minimal stubs if missing.

## Acceptance Test
Build passes with zero CS0103/CS0117/CS0246 errors referencing Wallet, CarController.IsDriven, or WantedSystem.OnStarsChanged.

## Size / Performance Limit
<=3 files, no runtime overhead.

## Files Likely to Change
- `game/Assets/Scripts/Core/Wallet.cs`
- `game/Assets/Scripts/Vehicles/CarController.cs`
- `game/Assets/Scripts/Crime/WantedSystem.cs`
