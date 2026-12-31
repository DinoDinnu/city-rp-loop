# 071 - 012a. ClipRecorder circular buffer implementation

## Goal
Implement ClipRecorder.cs with a circular RenderTexture buffer supporting configurable duration, FPS, and resolution. Provide a simple API: StartRecording(), StopRecording(), SaveLastNSeconds(float seconds).

## Acceptance Test
Build passes; unit test verifies buffer wraps correctly and produces expected frame count; manual test shows button records and saves a clip to gallery.

## Size / Performance Limit
Recording overhead <10% frame time on low-end device; <=5 new/modified files.

## Files Likely to Change
- `game/Assets/Scripts/Recording/ClipRecorder.cs`
- `game/Assets/Scripts/Recording/ClipRecorderTests.cs`
- `game/Assets/Tests/Recording/ClipRecorderTest.asmdef`
