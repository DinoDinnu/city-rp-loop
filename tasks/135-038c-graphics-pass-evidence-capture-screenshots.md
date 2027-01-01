# 135 - 038c. Graphics pass evidence capture (screenshots + metrics)

## Goal
Capture before/after screenshots (day/night, near/far) and log APK size delta, average frame time, and peak memory on a low-end Android device to satisfy the acceptance test for task 038.

## Acceptance Test
Screenshots saved to game/BuildReports/GraphicsPass/; metrics JSON written with apkSizeMb, avgFrameTimeMs, peakMemoryMb; values meet 30 FPS / <1.5 GB / <200 MB targets.

## Size / Performance Limit
No code size impact; logging only.

## Files Likely to Change
- `game/Assets/Editor/BuildReportLogger.cs`
- `game/BuildReports/GraphicsPass/before_day.png`
- `game/BuildReports/GraphicsPass/after_day.png`
- `game/BuildReports/GraphicsPass/before_night.png`
- `game/BuildReports/GraphicsPass/after_night.png`
- `game/BuildReports/GraphicsPass/metrics.json`
