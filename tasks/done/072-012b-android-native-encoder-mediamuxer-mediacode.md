# 072 - 012b. Android native encoder (MediaMuxer/MediaCodec) and MediaProjection flow

## Goal
Create a minimal Android library (AndroidClipEncoder.aar) that encodes frames to MP4 using MediaCodec/MediaMuxer. Wire Unity side to request MediaProjection permission, pass frames from the circular buffer, and save the resulting file to MediaStore (gallery).

## Acceptance Test
Build passes; on device, tapping the clip button prompts for screen-capture permission once, records configured seconds, and a playable MP4 appears in the gallery.

## Size / Performance Limit
Encoder adds <5 MB to APK; encoding runs on background thread without stalling main thread; <=4 new/modified files.

## Files Likely to Change
- `game/Assets/Plugins/Android/AndroidClipEncoder.aar`
- `game/Assets/Scripts/Recording/AndroidClipBridge.cs`
- `game/Assets/Scripts/Recording/ClipRecorder.cs`
- `game/Assets/Plugins/Android/AndroidManifest.xml`
