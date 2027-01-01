# 068 - 009a. Null-guard UI references in SettingsMenu

## Goal
Add null checks for all serialized UI references in SettingsMenu.Awake to prevent NullReferenceException if inspector references are missing.

## Acceptance Test
Build passes; SettingsMenu opens without errors when some UI references are unassigned in inspector; existing settings functionality still works.

## Size / Performance Limit
<=3 files changed; APK size impact negligible.

## Files Likely to Change
- `game/Assets/Scripts/UI/SettingsMenu.cs`
