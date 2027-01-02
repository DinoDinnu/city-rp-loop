# 080 - Verify CarController.IsDriven and Wallet namespace resolution

## Goal
Ensure CarController.IsDriven property and Wallet.Instance/Add methods compile with correct namespaces/usings in the project.

## Acceptance Test
Project builds successfully with no compile errors related to CarController or Wallet references in NPCSpeechStub.cs and TaxiJobStub.cs.

## Size / Performance Limit
No size/performance impact; compile-time fix only.

## Files Likely to Change
- `game/Assets/Scripts/Vehicles/CarController.cs`
- `game/Assets/Scripts/Economy/Wallet.cs`
- `game/Assets/Scripts/NPC/NPCSpeechStub.cs`
- `game/Assets/Scripts/Jobs/TaxiJobStub.cs`
