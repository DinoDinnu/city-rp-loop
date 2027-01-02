# 179 - 012b-1. Implement AndroidClipEncoder.aar with MediaCodec/MediaMuxer

## Goal
Create the Android library (AndroidClipEncoder.aar) that encodes raw frames to MP4 using MediaCodec and MediaMuxer on a background thread, with configurable resolution, bitrate, and duration.

## Acceptance Test
AAR builds successfully; unit test on device encodes 5 seconds of dummy frames to a playable MP4 without main-thread stalls; APK size increase <5 MB.

## Size / Performance Limit
AAR <5 MB; encoding runs on background thread; 30 FPS maintained on low-end device during recording.

## Files Likely to Change
- `game/Assets/Plugins/Android/AndroidClipEncoder.aar`
- `game/Assets/Plugins/Android/AndroidManifest.xml`
