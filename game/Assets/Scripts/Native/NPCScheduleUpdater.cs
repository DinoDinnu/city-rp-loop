using System.Collections.Generic;
using MobileRP.NPC;
using UnityEngine;

namespace MobileRP.Native
{
    /// <summary>
    /// Batch daily-schedule selection for all NPCs. Uses the Rust helper when
    /// present, otherwise the identical C# implementation. Output indexes
    /// match the entries produced by NPCDataFactory.GenerateSchedule.
    /// </summary>
    public static class NPCScheduleUpdater
    {
        public static void UpdateAll(IList<NPCData> npcs, float hour)
        {
            if (npcs == null) return;
            int count = npcs.Count;
            if (count == 0) return;

            var inputs = new ScheduleInput[count];
            var outputs = new ScheduleOutput[count];
            for (int i = 0; i < count; i++)
            {
                NPCData npc = npcs[i];
                inputs[i] = new ScheduleInput
                {
                    hour = hour,
                    homeX = npc.homePosition.x,
                    homeZ = npc.homePosition.z,
                    workX = npc.workplacePosition.x,
                    workZ = npc.workplacePosition.z,
                    job = (int)npc.job
                };
            }

            NativeBridge.UpdateSchedules(inputs, count, outputs);

            for (int i = 0; i < count; i++)
            {
                NPCData npc = npcs[i];
                ScheduleOutput output = outputs[i];
                npc.currentScheduleIndex = output.index;
                if (npc.dailySchedule == null) continue;
                if (output.index < 0 || output.index >= npc.dailySchedule.Length) continue;
                ScheduleEntry entry = npc.dailySchedule[output.index];
                entry.targetPosition = new Vector3(output.targetX, entry.targetPosition.y, output.targetZ);
                entry.activity = ActivityName(output.activity);
                npc.dailySchedule[output.index] = entry;
            }
        }

        public static string ActivityName(int activity)
        {
            switch (activity)
            {
                case NativeAbi.ActivitySleep: return "sleep";
                case NativeAbi.ActivityEat: return "eat";
                case NativeAbi.ActivityWork: return "work";
                case NativeAbi.ActivityShop: return "shop";
                case NativeAbi.ActivitySocial: return "social";
                default: return "unknown";
            }
        }
    }
}
