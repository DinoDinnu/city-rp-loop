# 081 - Assign bubblePrefab, farePanelPrefab, and markerPrefab in Inspector

## Goal
Configure the required prefab references on NPCSpeechStub and TaxiJobStub components so subtitle bubbles and fare UI appear for acceptance-test screenshots.

## Acceptance Test
Scene runs with 10 NPCs showing subtitle bubbles on interaction; taxi job displays fare panel and pickup/drop markers; screenshots captured.

## Size / Performance Limit
Prefab assignments only; no runtime cost increase.

## Files Likely to Change
- `game/Assets/Scenes/VerticalSlice.unity`
- `game/Assets/Prefabs/UI/SpeechBubble.prefab`
- `game/Assets/Prefabs/UI/FarePanel.prefab`
- `game/Assets/Prefabs/Markers/JobMarker.prefab`
