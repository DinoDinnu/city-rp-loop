# 185 - 077b - Add Debug.Log for TimeManager availability toggle in PlayerStats

## Goal
Add Debug.Log statements in PlayerStats when TimeManager reference is acquired or lost so the retry cooldown behavior can be verified via logcat without a dedicated profiler build.

## Acceptance Test
Build passes; logcat shows 'TimeManager found' when reference is acquired and 'TimeManager lost' when reference becomes null; stats drains work once TimeManager spawns.

## Size / Performance Limit
<=1 file changed; ~5 lines added; no per-frame allocations.

## Files Likely to Change
- `game/Assets/Scripts/Player/PlayerStats.cs`
