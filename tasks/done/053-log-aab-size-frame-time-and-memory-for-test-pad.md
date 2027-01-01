# 053 - Log AAB size, frame time, and memory for test PAD pack build

## Goal
After building the AAB with the test PAD pack, record base AAB size, on-device frame time, and peak memory into the performance log so task 002's acceptance test is fully satisfied.

## Acceptance Test
Log entries exist showing base AAB size under 200 MB, frame time at 30 FPS target on the test device, and memory within 1.5 GB; screenshot checked; no code changes beyond logging if needed.

## Size / Performance Limit
<=2 files; base AAB stays under 200 MB; logging adds no measurable frame cost.

## Files Likely to Change
- `game/Assets/Scripts/Core/PADSetup.cs`
