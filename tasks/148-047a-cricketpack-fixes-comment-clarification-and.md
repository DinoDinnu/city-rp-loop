# 148 - 047a. CricketPack fixes - comment clarification and collider disabling

## Goal
Fix two issues in CricketPack.cs: (1) clarify the seasonEndTime comment to correctly reflect that 1 in-game day = 24 minutes real time (not 60 seconds per hour), and (2) disable colliders on procedural pitch and stumps cubes so they don't block player/NPC movement.

## Acceptance Test
Build passes, CricketPack.cs compiles, comment updated, colliders disabled on pitch/stumps objects, no regression in event activation/deactivation.

## Size / Performance Limit
Single file edit (~12 KB), no size/perf impact.

## Files Likely to Change
- `game/Assets/Scripts/Events/CricketPack.cs`
