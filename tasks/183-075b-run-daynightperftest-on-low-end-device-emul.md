# 183 - 075b - Run DayNightPerfTest on low-end device/emulator

## Goal
Execute the day/night cycle performance test on a low-end Android device or emulator, capture average frame time and peak memory, and write real values into game/Logs/daynight_perf.log replacing PENDING placeholders.

## Acceptance Test
game/Logs/daynight_perf.log contains numeric Avg Frame Time (ms) and Peak Memory (MB) values (not PENDING), and both meet 30 FPS target (≤33.3 ms) and memory budget (≤1.5 GB).

## Size / Performance Limit
Test runtime only; no runtime overhead added to the game build.

## Files Likely to Change
- `game/Assets/Editor/DayNightPerfTest.cs`
- `game/Logs/daynight_perf.log`
