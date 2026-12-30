# 041 - 041. Final polish and Play Store readiness

## Goal
Privacy policy, icons, store listing assets, final performance/size audit, low-end device validation.

## Acceptance Test
Build passes producing final AAB; tests pass; screenshots checked; frame time and memory logged on low-end phone; base under 200 MB.

## Size / Performance Limit
Base under 200 MB; 30 FPS; memory under 1.5 GB.

## Files Likely to Change
- `game/Assets/Plugins/Android/`
- `game/ci/build.sh`
- `game/Assets/Scripts/UI/MainMenu.cs`
