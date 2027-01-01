# 055 - Tilt steering input stub in CarController

## Goal
Add a tilt (gyro/accelerometer) steering option stub to CarController alongside the touch wheel, selectable via a steering-style enum, so the wheel + tilt option from the task goal exists. Default to wheel; tilt reads device input but is inert until calibrated in a later controls task.

## Acceptance Test
Build passes; toggling steering style to tilt compiles and logs device tilt values in editor/device test; no frame time regression; APK size impact logged.

## Size / Performance Limit
<=2 files changed; APK +<0.5 MB; no per-frame allocations in input read.

## Files Likely to Change
- `game/Assets/Scripts/Vehicles/CarController.cs`
