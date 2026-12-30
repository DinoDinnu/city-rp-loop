# 023 - 023. NPC voice profiles + audio research

## Goal
Player Systems 7: voice profiles (pitch/speed/tone/style); compare pitch-shifted original clip bank vs Android TTS per docs, pick smallest, log size impact; player voice option.

## Acceptance Test
Build passes, tests pass, audio plays; frame time, memory, APK + size-impact log.

## Size / Performance Limit
Voice bank <15 MB or TTS 0 MB; <=12 files.

## Files Likely to Change
- `game/Assets/Scripts/NPC/VoiceProfiles.cs`
- `game/Assets/Scripts/NPC/TTSOrClips.md`
