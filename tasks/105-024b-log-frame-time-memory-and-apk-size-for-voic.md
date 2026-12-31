# 105 - 024b. Log frame time, memory, and APK size for voice options acceptance test

## Goal
Run the game on a low-end Android device (or emulator simulating 2-4 GB RAM), open the Voice Options screen, and record frame time (ms), memory usage (MB), and APK/AAB size. Append results to the acceptance test log.

## Acceptance Test
Log entry added to game/Logs/acceptance-tests.log with fields: task=024, frame_time_ms, memory_mb, apk_size_mb, aab_size_mb, device_model, timestamp. All values within target limits (30 FPS => frame_time <= 33 ms, memory <= 1500 MB, base APK <= 200 MB).

## Size / Performance Limit
No code changes; profiling run only. Log entry < 1 KB.

## Files Likely to Change
- `game/Logs/acceptance-tests.log`
