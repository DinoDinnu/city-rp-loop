# 168 - Fix DowntownBuilder namespace resolution for PropMaterialFactory

## Goal
Ensure DowntownBuilder.cs can resolve MobileRP.City.PropMaterialFactory by adding the correct using statement or verifying namespace alignment so the build compiles.

## Acceptance Test
Build passes without CS0246 errors for PropMaterialFactory; DowntownBuilder compiles and references the factory correctly.

## Size / Performance Limit
<=1 file change; no runtime overhead.

## Files Likely to Change
- `game/Assets/Scripts/City/DowntownBuilder.cs`
