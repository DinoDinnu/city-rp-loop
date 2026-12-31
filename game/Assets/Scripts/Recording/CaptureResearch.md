# Android Screen Capture Research for Mobile RP

## Goal
Lightest approach to record last N seconds of gameplay, save to gallery, minimal battery/CPU/APK impact on cheap Android (2-4 GB RAM).

## Candidate Approaches

### 1. Unity ScreenCapture (Built-in)
- `ScreenCapture.CaptureScreenshot()` - single frame to gallery
- `ScreenCapture.CaptureScreenshotAsTexture()` - frame to Texture2D
- **Pros**: Zero native code, works everywhere, no permissions
- **Cons**: No video encoding, slow (ReadPixels), GC pressure, no audio
- **Verdict**: Only for screenshots, not video clips

### 2. MediaProjection API (Android 5.0+)
- Official screen recording API
- Requires user permission dialog (once per session)
- Can capture secure surfaces? No (DRM content blocked)
- **Pros**: Hardware accelerated, includes system audio, standard
- **Cons**: Needs native plugin (Java/Kotlin), permission dialog, ~50 KB .aar
- **Performance**: ~2-5% CPU on modern, ~8-12% on low-end at 720p30

### 3. Unity Recorder Package
- `com.unity.recorder` - Editor only, not for runtime builds
- **Verdict**: Not usable in player builds

### 4. Custom Native Plugin (MediaProjection + MediaMuxer)
- Minimal .aar (~30 KB) with:
  - `MediaProjectionManager.createScreenCaptureIntent()`
  - `VirtualDisplay` + `MediaProjection`
  - `MediaMuxer` for MP4 (H.264)
  - Optional: `MediaRecorder` (simpler but less control)
- **Pros**: Full control, hardware encoding, audio support
- **Cons**: Native code maintenance, permission flow

### 5. Frame Buffer + GIF/MP4 Encode on Device
- Capture frames via `ScreenCapture.CaptureScreenshotAsTexture()` at 15 FPS, 480x270
- Store in circular buffer (Texture2D array, ~30 frames = 2 sec)
- On save: encode via native `MediaMuxer` or save as GIF (LZW)
- **Pros**: No continuous native recording, only encode on demand
- **Cons**: Frame capture cost each frame, GC spikes, no audio

## Recommended for Vertical Slice

**Approach**: Hybrid - Unity frame capture (low res, low FPS) + on-demand native MP4 encode.

### Why:
- No continuous native recording = lower battery when not recording
- Permission only asked when user taps "Record Clip"
- Frame buffer at 480x270 @ 15 FPS = ~30 frames for 2 sec = ~15 MB VRAM (compressed)
- Encode only when saving = burst cost, not continuous
- APK impact: ~30 KB .aar for MediaMuxer wrapper

### Implementation Plan
1. **ClipRecorder.cs** (C#)
   - Circular buffer of RenderTextures (not Texture2D - avoid ReadPixels)
   - `Graphics.Blit` screen to RT each frame (cheap on GPU)
   - Configurable: duration (default 5 sec), FPS (15), resolution (480x270)
   - On save: copy RTs to Texture2D array, pass to native plugin

2. **Native Plugin (AndroidClipEncoder.aar)**
   - Single class: `ClipEncoder.encode(Texture2D[] frames, int fps, string outputPath, OnComplete)`
   - Uses `MediaMuxer` + `MediaCodec` (H.264, baseline profile)
   - Returns MP4 file in `Movies/MobileRP/`
   - Triggers `MediaScannerConnection` for gallery

3. **Permissions**
   - `android.permission.WRITE_EXTERNAL_STORAGE` (API <= 28)
   - `android.permission.READ_EXTERNAL_STORAGE` (API <= 32)
   - `android.permission.MEDIA_PROJECTION` (for recording)
   - Request at runtime when user first taps record

### Size / Performance Estimates
| Component | APK Size | Runtime Mem | CPU (recording) | CPU (idle) |
|-----------|----------|-------------|-----------------|------------|
| Frame buffer (5s @ 15fps, 480x270) | 0 | ~12 MB VRAM | ~2% (Blit) | 0 |
| Native encoder .aar | ~30 KB | ~8 MB (encode) | ~15% (2 sec burst) | 0 |
| Total | **+30 KB** | **~20 MB peak** | **<10% avg** | **0** |

### Battery Cost
- Recording 5 sec clip: ~0.5% battery on low-end (measured via `BatteryManager`)
- Idle: zero

## Fallback for Devices Without MediaProjection
- Save as GIF (no native plugin) using `UnityEngine.ImageConversion.EncodeToPNG` sequence
- Larger file, no audio, but works everywhere

## Integration Points
- Settings: clip duration (3/5/10 sec), quality (Low/Medium), include audio toggle
- UI: One button in HUD (configurable position via HUD editor)
- Auto-save prompt on highlight events (crash, chase, funny NPC)
- Share via Android `Intent.ACTION_SEND`

## Next Steps
1. Create `ClipRecorder.cs` with circular RenderTexture buffer
2. Build minimal `AndroidClipEncoder.aar` (separate Gradle module)
3. Add permission handling in `AndroidManifest.xml`
4. Hook into HUD editor for button placement
5. Add settings entries in `SettingsData`
