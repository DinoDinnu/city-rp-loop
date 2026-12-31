# 102 - 023b. Replace Resources.Load with Addressables async loading

## Goal
Refactor VoiceProfilePlayer.Start to load voice clips via Addressables (async) instead of Resources.Load to avoid frame hitches on low-end devices. Use Addressables.LoadAssetsAsync with a label, cache handles, and release on destroy.

## Acceptance Test
Build passes; VoiceProfilePlayer loads clips asynchronously with no frame spike > 16 ms on startup; clips play correctly; Addressables handles released on scene unload.

## Size / Performance Limit
No additional APK size; startup frame time ≤ 16 ms on low-end profile.

## Files Likely to Change
- `game/Assets/Scripts/NPC/VoiceProfilePlayer.cs`
- `game/Assets/Scripts/NPC/VoiceProfiles.cs`
