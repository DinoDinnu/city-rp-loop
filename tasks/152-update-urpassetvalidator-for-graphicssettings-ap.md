# 152 - Update URPAssetValidator for GraphicsSettings API compatibility and renderer data type verification

## Goal
Modify URPAssetValidator.cs to safely access GraphicsSettings (using GetGraphicsSettings() if available, otherwise static customRenderPipeline) and verify UniversalRenderPipelineAsset.scriptableRendererData type so rendererList.Contains works correctly.

## Acceptance Test
Validation runs without errors on the project's Unity version; logs show correct pipeline assignment and no Missing Script warnings; renderer list repair works as expected.

## Size / Performance Limit
<=2 files changed; editor-only; no runtime cost; APK size unchanged.

## Files Likely to Change
- `game/Assets/Editor/URPAssetValidator.cs`
