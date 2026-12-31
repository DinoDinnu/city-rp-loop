# 084 - Wire VerticalSlice.unity prefabs and scene references

## Goal
Assign all required prefabs (player, car, 10 NPCs, taxi job markers, UI panels, clip button) and scene references in the VerticalSlice.unity scene so the slice runs end-to-end in the Editor and on device.

## Acceptance Test
VerticalSlice.unity opens, enters Play Mode, player can move, enter/exit car, see 10 NPCs with speech bubbles, start taxi job, open settings, and press clip button without missing reference errors. Screenshot captured.

## Size / Performance Limit
Scene setup only; must keep total scene memory <1.5 GB and build size contribution <50 MB. <=5 files touched.

## Files Likely to Change
- `game/Assets/Scenes/VerticalSlice.unity`
- `game/Assets/Prefabs/Player.prefab`
- `game/Assets/Prefabs/Car.prefab`
- `game/Assets/Prefabs/NPC.prefab`
- `game/Assets/Prefabs/TaxiJobMarker.prefab`
- `game/Assets/Prefabs/UI/SettingsPanel.prefab`
- `game/Assets/Prefabs/UI/ClipButton.prefab`
