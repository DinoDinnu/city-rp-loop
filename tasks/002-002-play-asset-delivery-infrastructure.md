# 002 - 002. Play Asset Delivery infrastructure

## Goal
Set up Android App Bundle + PAD base/install-time/on-demand packs early so later districts and event packs can use them.

## Acceptance Test
AAB build passes with one test PAD pack; tests pass; screenshot checked; frame time, memory, AAB size logged.

## Size / Performance Limit
Base AAB under 200 MB; <=12 files.

## Files Likely to Change
- `game/Assets/Scripts/Core/PADSetup.cs`
- `game/Assets/Plugins/PADConfig`
- `game/ProjectSettings/ProjectSettings.asset`
