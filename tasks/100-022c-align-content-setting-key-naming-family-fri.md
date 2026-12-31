# 100 - 022c. Align content-setting key naming (Family-friendly vs FamilyFriendly)

## Goal
Decide on a single key name for the content setting across code and data, update JSON keys and any references to match, and document the choice.

## Acceptance Test
Build passes; JSON files and NPCSpeech.cs use the same key consistently; no key-mismatch warnings in logs; decision documented in a short comment.

## Size / Performance Limit
Trivial change; no size/performance impact.

## Files Likely to Change
- `game/Assets/Localization/npc_lines_en.json`
- `game/Assets/Localization/npc_lines_hi.json`
- `game/Assets/Localization/npc_lines_te.json`
- `game/Assets/Scripts/NPC/NPCSpeech.cs`
