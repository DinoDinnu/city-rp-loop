# 127 - 035a. Verify DistrictDefs PropDef fields for BazaarBuilder

## Goal
Ensure DistrictDefs.cs defines static PropDef fields (Shop, InteriorMarker, MarketStall, ChaiStall, StreetLight) so BazaarBuilder compiles without errors.

## Acceptance Test
Build passes with zero CS0117/CS0103 errors referencing DistrictDefs.PropDef fields; log confirms compilation success.

## Size / Performance Limit
<=2 files changed; no APK size increase.

## Files Likely to Change
- `game/Assets/Scripts/City/DistrictDefs.cs`
