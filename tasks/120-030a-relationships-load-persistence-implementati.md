# 120 - 030a. Relationships.Load persistence implementation

## Goal
Implement Relationships.Load() to restore player-NPC relationship values from PlayerPrefs across sessions, replacing the placeholder that clears without restoring.

## Acceptance Test
Build passes; unit test verifies Load() restores saved relationship values after a new session starts; frame time, memory, APK size logged.

## Size / Performance Limit
<=3 files changed; minimal allocation; no new dependencies.

## Files Likely to Change
- `game/Assets/Scripts/NPC/Relationships.cs`
