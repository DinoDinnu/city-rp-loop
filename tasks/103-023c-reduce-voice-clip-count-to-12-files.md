# 103 - 023c. Reduce voice clip count to ≤ 12 files

## Goal
Consolidate the ~90 proposed clip files into ≤ 12 files by reducing context variants and packing multiple lines per clip (e.g., one clip per language with indexed segments, or fewer contexts). Update VoiceProfiles.cs and the research doc accordingly.

## Acceptance Test
Build passes; total voice clip files ≤ 12; VoiceProfilePlayer can still play varied lines per context via segment indexing; research doc updated with new count and size log.

## Size / Performance Limit
Voice bank ≤ 15 MB; clip file count ≤ 12.

## Files Likely to Change
- `game/Assets/Scripts/NPC/VoiceProfiles.cs`
- `game/Assets/Scripts/NPC/TTSOrClips.md`
- `game/Assets/Audio/Voice/`
