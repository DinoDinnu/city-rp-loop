# 093 - 020c. Fix NPCDataFactory.GenerateSchedule invalid time block

## Goal
Fix TaxiDriver schedule generation where workStart=6f creates an invalid 7f→6f 'eat' block; ensure all schedule entries have startHour < endHour.

## Acceptance Test
Unit test passes for all job types; generated schedules have no overlapping or inverted time blocks; TaxiDriver schedule shows valid eat/work/sleep blocks in correct order.

## Size / Performance Limit
Single file fix; no runtime performance impact; APK size unchanged.

## Files Likely to Change
- `game/Assets/Scripts/NPC/NPCDataFactory.cs`
