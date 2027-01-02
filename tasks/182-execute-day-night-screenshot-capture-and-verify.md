# 182 - Execute day/night screenshot capture and verify output

## Goal
Run the editor tool MobileRP/Tools/Capture Day & Night Screenshots to generate day.png and night.png, then verify both files exist under game/Screenshots with visibly different lighting.

## Acceptance Test
game/Screenshots/day.png and game/Screenshots/night.png exist, are non-zero size, and show distinct day vs night lighting when opened.

## Size / Performance Limit
No runtime impact; editor-only operation.

## Files Likely to Change
- `game/Screenshots/day.png`
- `game/Screenshots/night.png`
