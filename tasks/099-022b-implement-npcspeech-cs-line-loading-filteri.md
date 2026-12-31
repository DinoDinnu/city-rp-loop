# 099 - 022b. Implement NPCSpeech.cs line loading, filtering, and subtitle display

## Goal
Write NPCSpeech.cs to load line data for current language, filter by personality/mood/relationship/content-setting, pick a line, and show subtitle with configurable size and toggle.

## Acceptance Test
Build passes; unit test verifies filtering logic; in-game bump/honk/greet triggers correct subtitle in English/Hindi/Telugu; subtitle toggle and size setting work.

## Size / Performance Limit
Script <300 lines; runtime allocation minimal; no GC spikes during line selection.

## Files Likely to Change
- `game/Assets/Scripts/NPC/NPCSpeech.cs`
