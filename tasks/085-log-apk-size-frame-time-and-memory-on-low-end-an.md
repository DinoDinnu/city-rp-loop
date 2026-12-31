# 085 - Log APK size, frame time, and memory on low-end Android device

## Goal
Build an Android App Bundle (AAB), install on a 2-4 GB RAM test device, run the vertical slice for 2 minutes, and log APK size, average frame time (target <=33 ms), and peak memory (target <1.5 GB) to a CSV file.

## Acceptance Test
CSV log produced with columns: timestamp, apk_size_mb, avg_frame_ms, peak_memory_mb. Values meet targets: apk_size_mb < 200, avg_frame_ms <= 33, peak_memory_mb < 1536. Screenshot of device profiler attached.

## Size / Performance Limit
One-time profiling run; no runtime overhead in shipping build. <=2 files touched (build script + logger).

## Files Likely to Change
- `game/Assets/Editor/BuildAndProfileAndroid.cs`
- `game/Assets/Scripts/Debug/PerformanceLogger.cs`
