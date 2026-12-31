# 115 - Implement TiltSteering in TouchInput.HandleTiltInput

## Goal
Fill in TouchInput.HandleTiltInput so the Tilt steering style actually reads device accelerometer/gyro and applies steering input to the vehicle.

## Acceptance Test
With steering style set to Tilt, tilting the phone left/right turns the vehicle smoothly; unit test verifies non-zero steer output when simulated tilt changes.

## Size / Performance Limit
≤5 files changed; no new allocations per frame.

## Files Likely to Change
- `game/Assets/Scripts/Input/TouchInput.cs`
- `game/Assets/Scripts/Vehicles/CarController.cs`
- `game/Assets/Scripts/Settings/SettingsData.cs`
