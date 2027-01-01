# 147 - 046b. Verify Weather.ForceWeather indefinite duration handling

## Goal
Check Weather.ForceWeather implementation to confirm it accepts -1f for indefinite duration; if it clamps or rejects negative values, add a guard/clamp in DiwaliPack.StopFestival to pass a valid large duration (e.g., float.MaxValue) instead of -1f.

## Acceptance Test
Build passes; DiwaliPack.StopFestival calls Weather.ForceWeather with a non-negative duration; unit test or manual verification shows festival weather persists until explicitly cleared; frame time, memory, APK size logged.

## Size / Performance Limit
Single script edit; no new assets; PAD pack unchanged.

## Files Likely to Change
- `game/Assets/Scripts/Events/DiwaliPack.cs`
- `game/Assets/Scripts/Weather/Weather.cs`
