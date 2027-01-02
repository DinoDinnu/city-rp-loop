# 181 - 012b-3. On-device verification: permission, recording, playback, performance

## Goal
Run the full clip recording flow on a low-end Android device (2-4 GB RAM) and capture evidence: permission prompt appears once, configured-duration MP4 saves to gallery, video plays correctly, and frame time stays within budget.

## Acceptance Test
Device test passes: permission prompt → recording → gallery MP4 playable; frame time ≤33 ms during recording; memory ≤1.5 GB; APK size logged.

## Size / Performance Limit
Frame time ≤33 ms; memory ≤1.5 GB; APK size increase ≤5 MB from encoder.

## Files Likely to Change
- `game/Assets/Scripts/Recording/ClipRecorder.cs`
- `game/Assets/Plugins/Android/AndroidClipEncoder.aar`
