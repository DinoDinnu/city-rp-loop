# 098 - 022a. Add Hindi and Telugu NPC line data files

## Goal
Create npc_lines_hi.json and npc_lines_te.json with Casual and Family-friendly line sets matching the English structure, for 3-language subtitle acceptance test.

## Acceptance Test
Build passes; both JSON files exist under game/Assets/Localization/ with valid structure; subtitles appear in Hindi and Telugu when language is switched in-game.

## Size / Performance Limit
Each file <1 MB; total line data <3 MB.

## Files Likely to Change
- `game/Assets/Localization/npc_lines_hi.json`
- `game/Assets/Localization/npc_lines_te.json`
