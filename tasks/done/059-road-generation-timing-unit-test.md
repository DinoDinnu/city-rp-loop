# 059 - Road generation timing unit test

## Goal
Add a unit test asserting MapGenerator completes road network generation in under 2000 ms, matching the acceptance test limit.

## Acceptance Test
Test passes in CI; fails if generation exceeds 2000 ms; build passes.

## Size / Performance Limit
<=2 files; test only, no runtime code changes.

## Files Likely to Change
- `game/Assets/Scripts/City/Tests/MapGeneratorTimingTests.cs`
