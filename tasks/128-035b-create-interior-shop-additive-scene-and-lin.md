# 128 - 035b. Create Interior_Shop additive scene and link markers

## Goal
Add Interior_Shop.unity as a small additive scene (shop interior) and connect BazaarBuilder's InteriorMarker props to load it via Addressables/SceneManager.

## Acceptance Test
Build passes; entering a shop marker loads Interior_Shop additively; screenshot of interior captured; 30 FPS on low-end device, memory within budget.

## Size / Performance Limit
Scene + loader <=5 MB; <=3 files changed.

## Files Likely to Change
- `game/Assets/Scenes/Interior_Shop.unity`
- `game/Assets/Scripts/City/BazaarBuilder.cs`
- `game/Assets/Scripts/City/InteriorLoader.cs`
