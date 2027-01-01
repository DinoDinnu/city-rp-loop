# 158 - Remove unused usings in ScreenshotHarness

## Goal
Clean up ScreenshotHarness.cs by removing unused usings (System.Collections, UnityEngine.TestTools, UnityEngine.SceneManagement) to eliminate compiler warnings.

## Acceptance Test
Project compiles with zero warnings from ScreenshotHarness.cs; no functional change.

## Size / Performance Limit
1 file changed; editor-only; no runtime cost.

## Files Likely to Change
- `game/Assets/Scripts/Core/ScreenshotHarness.cs`
