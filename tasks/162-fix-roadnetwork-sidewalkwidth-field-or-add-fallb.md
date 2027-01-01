# 162 - Fix RoadNetwork sidewalkWidth field or add fallback in RoadMeshBuilder

## Goal
Ensure RoadMeshBuilder.BuildSidewalks compiles by either confirming RoadNetwork exposes sidewalkWidth or adding a default fallback value in the builder.

## Acceptance Test
Build passes with no compile errors; RoadMeshBuilder.BuildSidewalks uses sidewalkWidth (from RoadNetwork or fallback).

## Size / Performance Limit
<=2 files; no new assets; minimal code change.

## Files Likely to Change
- `game/Assets/Scripts/City/RoadMeshBuilder.cs`
- `game/Assets/Scripts/City/RoadNetwork.cs`
