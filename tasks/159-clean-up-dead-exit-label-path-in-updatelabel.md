# 159 - Clean up dead Exit label path in UpdateLabel

## Goal
Remove or refactor the unused 'Exit' label branch in EnterExitPromptButton.UpdateLabel since it only executes when not inside the vehicle, reducing dead code.

## Acceptance Test
Build passes; code review confirms the dead branch is removed or guarded; no functional regression in enter/exit prompt behavior.

## Size / Performance Limit
<=1 file changed; APK impact negligible; no runtime overhead.

## Files Likely to Change
- `game/Assets/Scripts/UI/EnterExitPromptButton.cs`
