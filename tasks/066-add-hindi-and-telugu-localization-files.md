# 066 - Add Hindi and Telugu localization files

## Goal
Create hi.json and te.json with translations for all keys present in en.json to satisfy the 3-language acceptance test.

## Acceptance Test
Both files exist under game/Assets/Localization/, are valid JSON, contain the same keys as en.json with Hindi and Telugu translations respectively. Total localization data remains under 2 MB.

## Size / Performance Limit
Localization data <2 MB total; no runtime performance impact.

## Files Likely to Change
- `game/Assets/Localization/hi.json`
- `game/Assets/Localization/te.json`
