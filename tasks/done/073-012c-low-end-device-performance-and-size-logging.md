# 073 - 012c. Low-end device performance and size logging

## Goal
Measure and log frame time, memory usage, APK size increase, and battery impact of the full clip recording pipeline on a representative low-end Android device (2-4 GB RAM). Document results in CaptureResearch.md.

## Acceptance Test
CaptureResearch.md updated with a table of measured values (frame time before/after, memory delta, APK size delta, battery drain per minute of recording). All values within the <10% frame-time budget.

## Size / Performance Limit
No runtime cost; documentation only.

## Files Likely to Change
- `game/Assets/Scripts/Recording/CaptureResearch.md`
