# 078 - 015a. SaveLoad MonoBehaviour lifecycle hook

## Goal
Create a lightweight MonoBehaviour (e.g., SaveLoadManager) that calls SaveLoad.Initialize() on start and SaveLoad.UpdateAutosave() in Update/FixedUpdate so autosave runs when the player system exists. Keep it under 50 lines, no extra dependencies.

## Acceptance Test
Build passes; autosave writes to PlayerPrefs at the configured interval (verify in log); no GC spikes; frame time and memory within budget.

## Size / Performance Limit
<5 KB code; <=2 files; no APK size increase.

## Files Likely to Change
- `game/Assets/Scripts/Core/SaveLoadManager.cs`
