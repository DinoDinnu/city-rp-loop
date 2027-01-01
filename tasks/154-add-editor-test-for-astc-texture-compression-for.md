# 154 - Add editor test for ASTC texture compression format

## Goal
Create an editor test that asserts EditorUserBuildSettings.androidTextureCompressionFormat equals AndroidTextureCompressionFormat.ASTC to satisfy the acceptance test's editor-test clause.

## Acceptance Test
Editor test passes in Unity Test Runner (EditMode) and fails if format is not ASTC.

## Size / Performance Limit
1 test file; no runtime cost.

## Files Likely to Change
- `game/Assets/Tests/Editor/TextureCompressionValidationTests.cs`
