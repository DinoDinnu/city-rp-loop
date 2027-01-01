# 177 - Verify memory accounting in BuildMetricsCollector

## Goal
Confirm that GC.GetTotalMemory plus Profiler.GetTotalAllocatedMemoryLong is intentional and does not double-count; switch to Profiler-only under DEVELOPMENT_BUILD if appropriate.

## Acceptance Test
BuildMetricsCollector.cs uses a single, documented memory measurement approach (Profiler-only in DEVELOPMENT_BUILD) and logs a clear comment explaining the choice.

## Size / Performance Limit
Negligible - measurement code only runs in test builds.

## Files Likely to Change
- `game/Assets/Scripts/City/BuildMetricsCollector.cs`
