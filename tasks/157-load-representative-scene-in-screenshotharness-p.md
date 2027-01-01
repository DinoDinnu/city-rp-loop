# 157 - Load representative scene in ScreenshotHarness performance test

## Goal
Modify RunPerformanceTest to load a representative gameplay scene (e.g., a district scene with NPCs/vehicles) so logged frame time and memory reflect actual gameplay.

## Acceptance Test
CI log shows average frame time and peak memory from a loaded gameplay scene; build passes; no files outside game/ touched.

## Size / Performance Limit
<=2 files changed; editor-only test change; no runtime cost to shipping build.

## Files Likely to Change
- `game/Assets/Scripts/Core/ScreenshotHarness.cs`
