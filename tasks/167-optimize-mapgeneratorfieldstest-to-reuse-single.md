# 167 - Optimize MapGeneratorFieldsTest to reuse single instance

## Goal
Refactor the unit test to create one MapGenerator instance and assert all five fields on it, instead of creating and destroying five separate instances.

## Acceptance Test
MapGeneratorFieldsTest.cs passes; only one GameObject/MapGenerator is instantiated and destroyed in the test; test runs faster and produces less GC pressure.

## Size / Performance Limit
<=1 file changed; no runtime cost in production code; test-only optimization.

## Files Likely to Change
- `game/Assets/Tests/MapGeneratorFieldsTest.cs`
