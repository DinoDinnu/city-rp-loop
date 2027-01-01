# 050 - Enforce ASTC texture compression for Android build

## Goal
Set Android texture compression to ASTC per the brief (verify androidTextureCompressionFormat / EditorUserBuildSettings.androidTextureCompressionFormat resolves to ASTC, not ETC2 default), and add an editor check that fails the build if it is not ASTC.

## Acceptance Test
Editor test asserts Android texture compression format is ASTC; build log prints the resolved format; debug APK still builds and blank scene runs at 30 FPS; APK size logged.

## Size / Performance Limit
<=4 files changed; no runtime cost; APK size logged.

## Files Likely to Change
- `game/ProjectSettings/ProjectSettings.asset`
- `game/Assets/Scripts/Core/Bootstrap.cs`
- `game/Assets/Scripts/Editor/BuildValidation.cs`
