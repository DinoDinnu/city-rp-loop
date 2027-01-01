# 175 - Remove unused System.Diagnostics using from BuildLogger.cs

## Goal
Clean up the BuildLogger.cs file by removing the unused System.Diagnostics namespace import.

## Acceptance Test
BuildLogger.cs compiles without the System.Diagnostics using statement and no references to it remain in the file.

## Size / Performance Limit
Negligible - code cleanup only.

## Files Likely to Change
- `game/Assets/Editor/BuildLogger.cs`
