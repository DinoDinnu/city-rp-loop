# 137 - 040a. Fix ShowSavePrompt fallback reset

## Goal
Ensure _promptShowing is reset to false in every branch of the no-UI-panel fallback in HighlightMarkers.ShowSavePrompt so the prompt never gets stuck when _shareSheet is null.

## Acceptance Test
Build passes; unit test verifies _promptShowing becomes false after ShowSavePrompt runs with null _shareSheet and valid clip path; no stuck prompt in manual test.

## Size / Performance Limit
<=2 files changed; no APK size increase.

## Files Likely to Change
- `game/Assets/Scripts/Recording/HighlightMarkers.cs`
