# 057 - Rigidbody velocity API compatibility check

## Goal
Verify the project's Unity version supports Rigidbody.linearVelocity; if targeting an older LTS without it, add a small compile-time version guard in CarController falling back to .velocity so the build compiles on both.

## Acceptance Test
Build passes on the project's Unity version; grep shows no raw use of the unsupported API without a guard; note in task log states which API is used and why; APK size unchanged.

## Size / Performance Limit
<=1 file changed; zero runtime cost (compile-time only).

## Files Likely to Change
- `game/Assets/Scripts/Vehicles/CarController.cs`
