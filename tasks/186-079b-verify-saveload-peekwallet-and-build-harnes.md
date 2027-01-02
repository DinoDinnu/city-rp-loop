# 186 - 079b - Verify SaveLoad.PeekWallet and build harness logging

## Goal
Ensure SaveLoad.PeekWallet method exists for LoadMenu to read wallet without full load; add build harness logging for frame time, memory, and APK size in acceptance test.

## Acceptance Test
Build passes; LoadMenu shows correct wallet from PeekWallet; CI/build output contains frame time (ms), memory (MB), and APK size (MB) logs.

## Size / Performance Limit
<5 KB code change; no asset size increase; APK delta <0.5 MB.

## Files Likely to Change
- `game/Assets/Scripts/Core/SaveLoad.cs`
- `game/Assets/Editor/BuildMetricsCollector.cs`
