# 086 - Verify TextMeshPro dependency or fallback to UnityEngine.UI.Text

## Goal
Ensure CharacterCreator compiles without missing TextMeshPro by either confirming the package is installed or replacing NameTag with UnityEngine.UI.Text.

## Acceptance Test
Project builds successfully; no compile errors related to TMPro; NameTag renders player name in-game.

## Size / Performance Limit
<=3 files changed; no APK size increase.

## Files Likely to Change
- `game/Assets/Scripts/Player/CharacterCreator.cs`
- `game/Assets/Scripts/Player/PlayerIdentity.cs`
