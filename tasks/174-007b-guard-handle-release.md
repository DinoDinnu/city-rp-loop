# 174 - 007b-guard-handle-release

## Goal
Guard Addressables.Release calls with handle.IsValid() checks to avoid warnings on invalid handles.

## Acceptance Test
Build passes; Addressables profiler shows no 'Release called on invalid handle' warnings; handle count returns to baseline after chunk unload.

## Size / Performance Limit
<=1 file changed; negligible CPU overhead for IsValid check.

## Files Likely to Change
- `game/Assets/Scripts/City/ChunkAddressables.cs`
