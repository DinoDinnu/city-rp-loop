# 145 - Verify TextMeshPro dependency for VoteButton

## Goal
Confirm TextMeshPro package is present for VoteButton.cs TMP_Text references.

## Acceptance Test
Build passes; VoteButton.cs compiles without TMP_Text errors; TextMeshPro package listed in manifest.json or Package Manager.

## Size / Performance Limit
No size increase; verification only.

## Files Likely to Change
- `game/Assets/Scripts/UI/VoteButton.cs`
- `game/Packages/manifest.json`
