# 061 - Verify MapGenerator public fields for DowntownBuilder

## Goal
Add a compile-time/unit check that MapGenerator exposes blocksX, blocksZ, blockSize, roadWidth, and sidewalkWidth as public fields; fix any missing or private fields so DowntownBuilder compiles without null-reference or missing-field errors.

## Acceptance Test
Build passes; a unit test asserts MapGenerator has these public fields with sane defaults; no null/missing-field errors when DowntownBuilder runs.

## Size / Performance Limit
<=4 files; no runtime cost; no size increase beyond a few KB.

## Files Likely to Change
- `game/Assets/Scripts/City/MapGenerator.cs`
- `game/Assets/Scripts/City/DowntownBuilder.cs`
- `game/Assets/Tests/MapGeneratorFieldsTest.cs`
