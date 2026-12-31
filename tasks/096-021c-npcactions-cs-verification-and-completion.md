# 096 - 021c. NPCActions.cs verification and completion

## Goal
Ensure NPCActions.cs exists with all action methods referenced by UtilityAI and BehaviorTree (walk, sit, work, shop, talk, eat, drive, flee, call police, fight, complain, laugh, gossip).

## Acceptance Test
Build passes; no missing method errors; each action method compiles and can be invoked from AI.

## Size / Performance Limit
Single file under 300 lines; actions use existing locomotion/interaction systems.

## Files Likely to Change
- `game/Assets/Scripts/NPC/NPCActions.cs`
