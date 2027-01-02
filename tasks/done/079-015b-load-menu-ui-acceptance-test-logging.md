# 079 - 015b. Load menu UI + acceptance test logging

## Goal
Add a minimal load menu scene/UI (button to load last save, show saved wallet/stats, back button) and capture the acceptance-test screenshot. Log frame time, memory, and APK size after build.

## Acceptance Test
Build passes; load menu opens, shows correct saved data, Load button restores player state; screenshot saved; frame time, memory, APK size logged to console/artifact.

## Size / Performance Limit
<50 KB UI assets; <=3 files; APK delta <1 MB.

## Files Likely to Change
- `game/Assets/Scripts/UI/LoadMenu.cs`
- `game/Assets/Scenes/LoadMenu.unity`
- `game/Assets/Scripts/Core/Bootstrap.cs`
