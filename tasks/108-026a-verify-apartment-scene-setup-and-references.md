# 108 - 026a. Verify apartment scene setup and references

## Goal
Confirm Interior_Apartment.unity exists, references Apartment.cs component, and has bed/fridge transforms assigned in the Inspector so acceptance-test screenshots can be captured.

## Acceptance Test
Open Interior_Apartment.unity in Editor; verify Apartment.cs is attached to a GameObject; verify bedTransform and fridgeTransform fields are assigned; scene loads without errors.

## Size / Performance Limit
No new assets; verification only.

## Files Likely to Change
- `game/Assets/Scenes/Interior_Apartment.unity`
- `game/Assets/Scripts/Home/Apartment.cs`
