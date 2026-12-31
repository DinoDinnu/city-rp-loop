# 101 - 023a. Add placeholder voice clips and verify import size

## Goal
Add at least one placeholder AudioClip per language/context (English, Hindi, Telugu × key contexts) so the 'audio plays' acceptance test passes. Import as Vorbis/PCM, measure actual Unity import size, and confirm total voice bank stays under 15 MB. Log size impact.

## Acceptance Test
Build passes; AudioClip placeholders exist for each language/context; VoiceProfilePlayer plays a clip without errors; Unity import size logged and total ≤ 15 MB.

## Size / Performance Limit
Voice bank ≤ 15 MB after import; ≤ 12 clip files total.

## Files Likely to Change
- `game/Assets/Audio/Voice/PlaceholderClips.meta`
- `game/Assets/Scripts/NPC/VoiceProfilePlayer.cs`
- `game/Assets/Scripts/NPC/VoiceProfiles.cs`
