# 012 - 012. Clip button (vertical slice)

## Goal
Player Systems 12 (early slice): research lightest Android screen-capture approach, one button records last N seconds, saves to gallery; log battery/size/perf cost.

## Acceptance Test
Build passes, tests pass, clip saved and screenshot of UI; frame time, memory, APK + battery cost logged.

## Size / Performance Limit
Recording cost <10% frame time; <=12 files.

## Files Likely to Change
- `game/Assets/Scripts/Recording/ClipRecorder.cs`
- `game/Assets/Scripts/Recording/CaptureResearch.md`
