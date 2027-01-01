# 150 - 048b. AAB size verification and Play policy checklist

## Goal
Build Android App Bundle, verify base module + all asset packs stay under 200 MB total, complete Google Play policy checklist in ValidationReport.md

## Acceptance Test
bundletool reports total download size <200 MB; ValidationReport.md policy checklist all items marked pass (ads only at calm moments, max one per session, visible close X, no video ads, offline playable, no prohibited content)

## Size / Performance Limit
AAB total ≤200 MB; build time <10 min

## Files Likely to Change
- `game/Assets/Scripts/Core/ValidationReport.md`
