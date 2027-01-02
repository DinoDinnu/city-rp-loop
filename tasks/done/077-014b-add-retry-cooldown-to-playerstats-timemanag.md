# 077 - 014b. Add retry cooldown to PlayerStats TimeManager lookup

## Goal
Add a retry cooldown/counter in PlayerStats.Update() so FindObjectOfType is not called every frame if TimeManager is missing, reducing CPU overhead.

## Acceptance Test
Build passes; PlayerStats no longer calls FindObjectOfType every frame when TimeManager is absent (verified via profiler or log); stats drains still work once TimeManager spawns.

## Size / Performance Limit
<=2 files changed; no new allocations per frame after cooldown active.

## Files Likely to Change
- `game/Assets/Scripts/Player/PlayerStats.cs`
