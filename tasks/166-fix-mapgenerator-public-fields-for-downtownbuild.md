# 166 - Fix MapGenerator public fields for DowntownBuilder compilation

## Goal
Ensure MapGenerator.cs declares blocksX, blocksZ, blockSize, roadWidth, and sidewalkWidth as public instance fields with sane defaults so DowntownBuilder compiles and the unit test passes.

## Acceptance Test
Build passes; MapGeneratorFieldsTest.cs passes; DowntownBuilder.cs compiles without missing-field errors; all five fields are public instance fields with reasonable default values (e.g., blocksX=10, blocksZ=10, blockSize=100f, roadWidth=12f, sidewalkWidth=3f).

## Size / Performance Limit
<=2 files changed; no runtime cost; no size increase beyond a few KB.

## Files Likely to Change
- `game/Assets/Scripts/City/MapGenerator.cs`
- `game/Assets/Tests/MapGeneratorFieldsTest.cs`
