# 054 - Fix PlayerController.cs misleading comment

## Goal
Update the header comment in PlayerController.cs that claims 'CharacterController-free' movement; the code requires and uses a CharacterController, so the comment must accurately describe the implementation. Comment-only edit, no logic changes.

## Acceptance Test
Build passes; PlayerController.cs contains no 'CharacterController-free' claim; movement behavior unchanged; screenshot checked; frame time, memory and APK size logged.

## Size / Performance Limit
<=2 files; no runtime changes; 30 FPS; memory <300 MB; APK <60 MB.

## Files Likely to Change
- `game/Assets/Scripts/Player/PlayerController.cs`
