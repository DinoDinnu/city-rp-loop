# 094 - 020d. Capture NPC spawning acceptance evidence

## Goal
Run the game on a low-end Android device (or emulator with 2-4 GB RAM) with 30 NPCs active; capture street-crowd screenshot, log frame time (30 FPS), memory usage, and APK size.

## Acceptance Test
Screenshot shows 30 NPCs on street; profiler shows 30 FPS (≤33 ms/frame); memory ≤1.5 GB; APK size logged; all logs saved to build report.

## Size / Performance Limit
No code changes; only profiling and logging.

## Files Likely to Change
- `game/Assets/Editor/BuildReportLogger.cs`
- `game/Assets/Tests/NPCSpawningPerformanceTest.cs`
