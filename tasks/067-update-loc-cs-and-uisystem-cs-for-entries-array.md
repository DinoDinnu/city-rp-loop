# 067 - Update Loc.cs and UISystem.cs for entries-array parsing and text-size hook

## Goal
Modify Loc.cs to parse the entries-array JSON format used in en.json/hi.json/te.json, and update UISystem.cs to apply the text-size setting from settings to all localized UI text. Verify the build passes and log frame time, memory, APK size, and capture screenshots in all three languages.

## Acceptance Test
Build passes, automated tests pass, screenshots show UI in English, Hindi, and Telugu with adjustable text size. Frame time, memory usage, and APK size are logged and within limits.

## Size / Performance Limit
No significant increase in APK size or memory; frame time on low-end device stays within 33 ms (30 FPS).

## Files Likely to Change
- `game/Assets/Scripts/Localization/Loc.cs`
- `game/Assets/Scripts/UI/UISystem.cs`
- `game/Assets/Scripts/Testing/BuildVerification.cs`
