# 136 - 039b. PhotoMode optimization and device verification

## Goal
Pool RenderTexture for screenshot captures to reduce GC allocations on low-end devices, and verify MediaStore save/share flow on API 29+ device with performance/size logging.

## Acceptance Test
Build passes on API 29+ device; PhotoMode captures reuse a single pooled RenderTexture (no per-capture allocation); MediaStore save and share sheet work; frame time, memory, and APK size logged and within limits.

## Size / Performance Limit
<=2 files changed; no increase in APK size; GC allocations per capture near zero; 30 FPS maintained during capture.

## Files Likely to Change
- `game/Assets/Scripts/Recording/PhotoMode.cs`
