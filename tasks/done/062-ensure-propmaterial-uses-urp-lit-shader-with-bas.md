# 062 - Ensure propMaterial uses URP Lit shader with _BaseColor

## Goal
Verify the prop material used by DowntownBuilder uses a shader with _BaseColor (URP Lit). If it uses the Standard shader or default cube material, switch to URP Lit (or set color via material.color fallback) so props render with intended colors.

## Acceptance Test
Build passes; screenshot of downtown shows colored props (not magenta/white); shader validated at runtime with a warning log if _BaseColor is missing; size impact logged.

## Size / Performance Limit
<=3 files; one shared material, no per-prop instances; no measurable frame-time or APK size increase.

## Files Likely to Change
- `game/Assets/Scripts/City/DowntownBuilder.cs`
- `game/Assets/Scripts/City/PropMaterialFactory.cs`
