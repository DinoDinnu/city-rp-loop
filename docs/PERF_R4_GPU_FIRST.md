# R4 - GPU-first performance audit (Mobile RP)

Policy: profile the GPU and memory before optimizing CPU. If the game is GPU- or
memory-bound on the target cheap Android device, cut draw calls, textures,
shadows, and LODs **instead of** adding native code.

## Static GPU baseline (reviewed 2027-01-02)

URP mobile asset (`game/Assets/Settings/URPMobile.asset`) already uses the
low-end preset:

| Setting | Value | Effect |
|---|---|---|
| HDR | off | no extra render target / bandwidth |
| MSAA | 1 (off) | no resolve pass |
| Render scale | 1.0 | native resolution, still capped by mobile quality |
| Main light shadows | off (`m_MainLightShadowsSupported: 0`, `m_ShadowDistance: 0`) | no shadow map pass |
| Additional lights | off (`m_AdditionalLightsRenderingMode: 0`, limit 0) | no per-object light loops |
| Additional light shadows | off | none |
| Reflection probe blending/box projection | off | no extra sampling |
| Terrain holes / decals | off | no extra shader variants |
| Color grading | LDR, 16-size LUT | cheap grading |
| Renderer features | none (`m_RendererFeatures: []`) | no extra blits |
| Renderer mode | Forward (`m_RenderingMode: 0`) | single pass on mobile |

Project settings: single built-in scene (`Main.unity`), URP pipeline, Android
IL2CPP, minSdk 23 / targetSdk 33, texture compression ASTC/ETC2 per platform.

## Known risky spots to watch on device

- `ChunkStreamer` chunk scenes (load radius 1 = 3x3 chunks) - highest draw-call risk.
- `DowntownBuilder` / `BazaarBuilder` generated props - many shared-material
  meshes can become many draw calls; check `BuildMetricsCollector`.
- `ClipRecorder` readback (`AsyncGPUReadback` / screenshot) - a readback stalls
  only when actively recording; it is off by default.
- Particles/transparent overlays from event packs (Diwali/Cricket) - overdraw risk.

## Required device profiling procedure before any CPU optimization

1. Build a **Development Build** with Autoconnect Profiler, install on the cheap
   Android test device.
2. Capture a 60-second run in the district with the taxi job active:
   - Unity Profiler: GPU module, Rendering module, Memory (Texture/Audio/Mesh).
   - `adb shell dumpsys gfxinfo com.mobile.rp framestats` for frame pacing.
   - `adb shell dumpsys meminfo com.mobile.rp` for PSS.
3. Write the baseline into `logs/perf.csv` (rows with `system=gpu_baseline`) or
   the incident-style report under `docs/`.
4. If GPU > 12 ms/frame or memory is near the low-end budget on a 720p device:
   - reduce chunk radius / merge chunk meshes / GPU instancing or static batching,
   - downscale textures (512 max for props, 1024 for hero assets) and pack atlases,
   - remove remaining transparencies and particle overdraw,
   - add LOD groups / culling distance for props,
   - keep native CPU helpers optional (Rust library is already optional and
     falls back to C#).
5. Only when GPU and memory are comfortably below budget should CPU systems be
   optimized with the Rust library (see `native/` and `logs/perf.csv`).

## Current status and limitation

No Android device is attached to this workspace/Codespace, so live GPU frame
capture could not be performed here. The static audit above confirms the URP
mobile profile is already GPU-light (shadows/HDR/MSAA/additional lights off).
`game/Assets/Scripts/Native/NativeDeviceBenchmark.cs` provides the on-device
R3 benchmark harness; run it on the cheap device and append the resulting
`perf_device.csv` rows to `logs/perf.csv` before final keep/drop decisions.
The Rust native library remains strictly optional: if missing, every system
runs the identical pure-C# implementation.
