# 141 - 042a. GhostImportExport serialization and friend code validation

## Goal
Implement GhostImportExport.cs to serialize/deserialize GhostProfile to JSON file and clipboard, generate/validate friend codes (base64 with checksum), and handle import/export UI hooks.

## Acceptance Test
Build passes; unit test verifies round-trip serialization of GhostProfile (<10 KB), friend code generation produces valid codes, invalid codes rejected, clipboard copy/paste works in Editor; screenshot of export/import UI shown.

## Size / Performance Limit
<5 KB added code; no runtime allocation spikes; APK size impact <50 KB.

## Files Likely to Change
- `game/Assets/Scripts/Ghost/GhostImportExport.cs`
- `game/Assets/Scripts/Ghost/GhostProfile.cs`
