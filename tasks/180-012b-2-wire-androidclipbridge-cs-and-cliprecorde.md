# 180 - 012b-2. Wire AndroidClipBridge.cs and ClipRecorder.cs for MediaProjection flow

## Goal
Implement Unity-side bridge to request MediaProjection permission once, capture frames from the circular buffer, pass them to the native encoder, and save the resulting MP4 to MediaStore (gallery).

## Acceptance Test
On device, tapping the clip button prompts for screen-capture permission once, records the configured duration, and a playable MP4 appears in the gallery; no main-thread hitches.

## Size / Performance Limit
No additional APK size beyond AAR; frame handoff <2 ms per frame on low-end device.

## Files Likely to Change
- `game/Assets/Scripts/Recording/AndroidClipBridge.cs`
- `game/Assets/Scripts/Recording/ClipRecorder.cs`
