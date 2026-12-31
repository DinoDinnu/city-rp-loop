# 088 - Ensure PlayerIdentityManager initializes before character creation

## Goal
Add PlayerIdentityManager to the bootstrap scene or make it auto-instantiate on first access so character creation can persist data reliably.

## Acceptance Test
CharacterCreator saves/loads PlayerIdentity without null-reference errors; PlayerIdentityManager.Instance is valid at startup.

## Size / Performance Limit
<=2 files; negligible runtime overhead.

## Files Likely to Change
- `game/Assets/Scripts/Player/PlayerIdentityManager.cs`
- `game/Assets/Scenes/Bootstrap.unity`
