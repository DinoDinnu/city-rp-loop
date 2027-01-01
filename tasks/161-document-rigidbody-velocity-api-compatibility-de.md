# 161 - Document Rigidbody velocity API compatibility decision

## Goal
Add a task log note to the finished task record explaining that Rigidbody.linearVelocity is used on Unity 2022.1+ with .velocity fallback on older LTS, and the reason (compile-time API compatibility).

## Acceptance Test
Task log contains the note with Unity version guard rationale; no code changes required.

## Size / Performance Limit
Documentation only; zero code or size impact.

## Files Likely to Change
- `tasks/057-rigidbody-velocity-api-compatibility-check.md`
