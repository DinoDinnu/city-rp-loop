# 173 - 007b-confirm-monobehaviour

## Goal
Confirm ChunkAddressables inherits from MonoBehaviour so StartCoroutine is available.

## Acceptance Test
Class declaration shows 'public class ChunkAddressables : MonoBehaviour' (or similar); StartCoroutine calls compile and run without MissingComponentException.

## Size / Performance Limit
<=1 file changed; no runtime performance impact.

## Files Likely to Change
- `game/Assets/Scripts/City/ChunkAddressables.cs`
