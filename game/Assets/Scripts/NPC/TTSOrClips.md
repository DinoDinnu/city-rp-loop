# NPC Voice: Clip Bank vs Android TTS — Research & Decision

## Goal
Choose the smallest, lowest-runtime-cost approach for NPC voice lines in Mobile RP.
Constraints:
- Voice bank < 15 MB or TTS 0 MB
- Must work offline (no network TTS)
- Support English, Hindi, Telugu
- Per-NPC voice variation (pitch/speed/tone)
- Low-end Android (2–4 GB RAM), 30 FPS target

---

## Option A: Pitch-Shifted Original Clip Bank

### Approach
- Record a small set of original lines per language (e.g., 30 lines × 3 languages = 90 clips)
- Short clips: 1–2 seconds each, mono, 22 kHz, Opus/Ogg ~ 8–12 kbps
- At runtime, vary pitch (±0.5 octaves) and speed (±20%) per NPC profile
- Store in Addressables pack (optional) or base APK

### Size Estimate
| Item | Count | Duration | Bitrate | Size |
|------|-------|----------|---------|------|
| English clips | 30 | 1.5 s avg | 12 kbps | ~68 KB |
| Hindi clips | 30 | 1.5 s avg | 12 kbps | ~68 KB |
| Telugu clips | 30 | 1.5 s avg | 12 kbps | ~68 KB |
| **Total** | **90** | — | — | **~200 KB** |

Even with 100 clips per language at 16 kbps: **~1.1 MB** — well under 15 MB.

### Pros
- Fully offline, no platform dependency
- Consistent voice character per NPC (same clip bank, different pitch)
- No runtime CPU cost beyond pitch shift (handled by AudioSource.pitch)
- Works identically on all Android versions
- No permission needed
- Easy to test in Editor

### Cons
- Limited vocabulary (only recorded lines)
- Repetition noticeable if clip bank too small
- Recording effort (but one-time, original voices)
- Pitch-shifting can sound artificial at extremes

---

## Option B: Android Text-to-Speech (TTS)

### Approach
- Use `android.speech.tts.TextToSpeech` via JNI
- System TTS engine must be installed (Google TTS pre-installed on most devices)
- Supports en-IN, hi-IN, te-IN locales
- Pitch/speed controllable via `setPitch()` / `setSpeechRate()`
- Zero asset size

### Size Estimate
- **0 MB** (uses system engine)

### Pros
- Unlimited vocabulary (any localized string)
- Zero download size
- Natural prosody for full sentences
- Per-language voices built into system

### Cons
- **Requires TTS engine installed** — not guaranteed on all cheap phones
- Voice quality varies wildly by device/manufacturer
- No offline guarantee: some engines download voice data on first use
- Latency: first utterance can take 500–2000 ms to initialize
- Cannot guarantee consistent voice character across devices
- JNI overhead, potential crashes on old Android versions
- No Editor support (stub only)
- Battery: TTS synthesis uses CPU
- No control over voice timbre/style beyond pitch/rate

---

## Option C: Hybrid (Recommended)

### Decision: **Clip Bank as primary, TTS as optional fallback**

### Rationale
1. **Size**: Clip bank ~200 KB–1 MB << 15 MB budget. No size pressure.
2. **Reliability**: Works on every device, no missing-engine risk.
3. **Consistency**: Same voice character across all players' phones.
4. **Performance**: `AudioSource.pitch` is free on mobile GPU audio mixer.
5. **Offline**: Guaranteed, no network, no downloads.
6. **Localization**: Record once per language; pitch variation gives 10× perceived variety.
7. **TTS fallback**: Keep TTS bridge for accessibility (screen-reader style) or future expansion, but default to clips.

### Implementation Plan
- Ship ~30 original lines per language (Casual + Family-friendly variants)
- Mono, 22 kHz, Opus in Addressable pack `voice-clips` (~300 KB)
- `VoiceProfile.useClipBank = true` by default
- `VoiceProfile.useTTS = false` by default; toggle in Voice Settings for accessibility
- Per-NPC `VoiceProfile` assigns pitch/speed/style; `VoiceProfilePlayer.PlayRandomClip()` picks line by context key
- Subtitles always show the full localized text

### Size Impact Log
| Asset | Size |
|-------|------|
| voice-clips (EN+HI+TE, 90 clips, Opus 12 kbps) | ~200 KB |
| VoiceProfiles.cs / VoiceSettings asset | < 5 KB |
| TTS bridge stub | < 2 KB |
| **Total** | **~210 KB** |

**Well under 15 MB limit.**

---

## Recording Spec (for clip bank)
- **Format**: Opus in Ogg container (Unity supports via `AudioClip` import)
- **Sample rate**: 22050 Hz (mono)
- **Bitrate**: 12 kbps (VBR)
- **Loudness**: -16 LUFS (mobile-friendly)
- **Naming**: `npc_{lang}_{context}_{variant}.ogg`
  - e.g., `npc_en_bumped_01.ogg`, `npc_hi_greet_03.ogg`
- **Contexts**: bumped, pushed, hit, near_miss, honk, steal, help, greet, ignore, complain, laugh, gossip
- **Variants per context**: 3–5
- **Speakers**: 2–3 voice actors per language (male/female), pitched to create 8+ distinct profiles

---

## Player Voice Option
- Player selects a `VoiceProfile` at character creation
- Used for player greetings/reactions only
- Same clip bank, different pitch/speed
- Stored in `VoiceSettings.playerVoice`

---

## Voice Settings Screen (UI)
- Global NPC style dropdown: Original / Deep / Light / Fast / Slow
  - Applies pitch/speed multiplier to all NPC profiles at runtime
- Toggle NPC speech on/off
- Subtitles on/off + size slider
- Per-language voice profile picker (optional override)
- Battery saver: reduces max concurrent voices (already in AudioSettings)

---

## Conclusion
**Clip bank wins** for Mobile RP's constraints. TTS kept as optional accessibility fallback only.
Log: `Voice bank ~200 KB, TTS 0 MB. Clip bank chosen. Total voice assets < 1 MB.`
