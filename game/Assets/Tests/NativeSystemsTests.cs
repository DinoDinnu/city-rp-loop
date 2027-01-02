using System.Runtime.InteropServices;
using NUnit.Framework;
using MobileRP.NPC;
using MobileRP.Native;

namespace MobileRP.Tests
{
    /// <summary>
    /// Tests for the optional Rust native library bridge and its pure-C# fallback.
    /// Editor tests run on the managed fallback; on-device the same expectations
    /// apply when NativeBridge.Backend is auto.
    /// </summary>
    public class NativeSystemsTests
    {
        [SetUp]
        public void SetUp()
        {
            NativeBridge.Backend = NativeBackend.Managed;
        }

        [TearDown]
        public void TearDown()
        {
            NativeBridge.ResetBackend();
        }

        [Test]
        public void AbiStructSizes_MatchRustLayout()
        {
            Assert.AreEqual(40, Marshal.SizeOf(typeof(NpcScoreInput)));
            Assert.AreEqual(24, Marshal.SizeOf(typeof(ScheduleInput)));
            Assert.AreEqual(20, Marshal.SizeOf(typeof(ScheduleOutput)));
            Assert.AreEqual(13, NativeAbi.ActionCount);
        }

        [Test]
        public void NpcScoring_MatchesUtilityAiRules()
        {
            var inputs = new[]
            {
                new NpcScoreInput
                {
                    hunger = 20f, energy = 30f, social = 25f, extraversion = 0.8f,
                    honesty = 0.9f, bravery = 0.8f, curiosity = 0.9f, hour = 10f,
                    mood = NativeAbi.MoodAngry, job = NativeAbi.JobTaxiDriver
                },
                new NpcScoreInput
                {
                    hunger = 90f, energy = 90f, social = 80f, extraversion = 0.9f,
                    honesty = 0.2f, bravery = 0.2f, curiosity = 0.1f, hour = 20f,
                    mood = NativeAbi.MoodHappy, job = NativeAbi.JobUnemployed
                }
            };
            var scores = new float[26];
            NativeBridge.ScoreNpcs(inputs, 2, scores);

            Assert.AreEqual(0.3f, scores[0], 1e-6f);      // Walk
            Assert.AreEqual(0.5f, scores[1], 1e-6f);      // Sit
            Assert.AreEqual(0.8f, scores[2], 1e-6f);      // Work (taxi starts 6)
            Assert.AreEqual(0.1f, scores[3], 1e-6f);      // Shop blocked by work time
            Assert.AreEqual(0.4f, scores[4], 1e-6f);      // Talk
            Assert.AreEqual(0.9f, scores[5], 1e-6f);      // Eat
            Assert.AreEqual(0.7f, scores[6], 1e-6f);      // Drive
            Assert.AreEqual(0.6f, scores[9], 1e-6f);      // Fight
            Assert.AreEqual(0f, scores[7], 1e-6f);        // Flee
            Assert.AreEqual(0.35f, scores[12], 1e-6f);    // Gossip

            Assert.AreEqual(0.1f, scores[13], 1e-6f);     // Walk (social ok)
            Assert.AreEqual(0.05f, scores[14], 1e-6f);    // Sit (energy ok)
            Assert.AreEqual(0f, scores[15], 1e-6f);       // Work (not work time)
            Assert.AreEqual(0.3f, scores[24], 1e-6f);     // Laugh (happy + extraverted)
        }

        [Test]
        public void NpcScoring_UtilityAiDecideAndAct_WorksOnFallback()
        {
            MobileRP.City.TimeManager.SetCurrentHour(12f);
            var data = new NPCData
            {
                job = JobType.Unemployed,
                needs = new Needs { hunger = 10f, energy = 80f, social = 80f },
                mood = Mood.Neutral,
                personality = new Personality { extraversion = 0.2f, curiosity = 0.1f }
            };
            var actions = new NPCActions(data);
            var ai = new UtilityAI(data, actions);
            Assert.IsTrue(ai.DecideAndAct());
            Assert.Greater(data.needs.hunger, 10f, "Eat should be selected and raise hunger");
        }

        [Test]
        public void ScheduleUpdate_AllNpcs_SelectsExpectedSlots()
        {
            var npcs = new System.Collections.Generic.List<NPCData>
            {
                NPCDataFactory.CreateRandom(UnityEngine.Vector3.zero, new UnityEngine.Vector3(10f, 0f, 20f), JobType.Unemployed),
                NPCDataFactory.CreateRandom(new UnityEngine.Vector3(1f, 0f, 2f), new UnityEngine.Vector3(30f, 0f, 40f), JobType.TaxiDriver)
            };
            NPCScheduleUpdater.UpdateAll(npcs, 10f);
            Assert.AreEqual(2, npcs[0].currentScheduleIndex);
            Assert.AreEqual("work", npcs[0].dailySchedule[2].activity);
            Assert.AreEqual(10f, npcs[0].dailySchedule[2].targetPosition.x, 1e-4f);
            Assert.AreEqual(20f, npcs[0].dailySchedule[2].targetPosition.z, 1e-4f);

            NPCScheduleUpdater.UpdateAll(npcs, 23.5f);
            Assert.AreEqual(5, npcs[0].currentScheduleIndex);
            Assert.AreEqual("sleep", npcs[0].dailySchedule[5].activity);
            Assert.AreEqual(0f, npcs[0].dailySchedule[5].targetPosition.x, 1e-4f);

            NPCScheduleUpdater.UpdateAll(npcs, 6.5f);
            Assert.AreEqual(2, npcs[1].currentScheduleIndex, "Taxi driver starts work at 6am");
            Assert.AreEqual("work", npcs[1].dailySchedule[2].activity);
        }

        [Test]
        public void ChunkPlanning_LoadsMissingAndUnloadsFarChunks()
        {
            int[] loaded = { 0, 0, 1, 0, 5, 5 };
            int[] loadOut = new int[18];
            int[] unloadOut = new int[6];
            int code = NativeBridge.PlanChunks(0, 0, 1, loaded, 3, loadOut, 9, unloadOut, 3,
                out int loadCount, out int unloadCount);
            Assert.AreEqual(0, code);
            Assert.AreEqual(7, loadCount);
            Assert.AreEqual(1, unloadCount);
            Assert.AreEqual(5, unloadOut[0]);
            Assert.AreEqual(5, unloadOut[1]);
            for (int i = 0; i < loadCount; i++)
            {
                Assert.LessOrEqual(UnityEngine.Mathf.Abs(loadOut[i * 2]), 1);
                Assert.LessOrEqual(UnityEngine.Mathf.Abs(loadOut[i * 2 + 1]), 1);
            }
        }

        [Test]
        public void GridPathfinder_FindsPathAroundWall_AndReportsNoPath()
        {
            const int size = 9;
            var blocked = new byte[size * size];
            for (int y = 0; y < size; y++)
            {
                if (y != 4) blocked[y * size + 4] = 1;
            }
            var path = new int[128 * 2];
            bool found = GridPathfinder.TryFindPath(size, size, blocked, 0, 0, 8, 0, true, path, out int cells);
            Assert.IsTrue(found);
            Assert.Greater(cells, 9);
            Assert.AreEqual(0, path[0]);
            Assert.AreEqual(0, path[1]);
            Assert.AreEqual(8, path[(cells - 1) * 2]);
            Assert.AreEqual(0, path[(cells - 1) * 2 + 1]);
            for (int i = 0; i < cells; i++)
            {
                int x = path[i * 2];
                int y = path[i * 2 + 1];
                Assert.AreEqual(0, blocked[y * size + x], $"Path crosses blocked cell at {x},{y}");
            }

            var fullWall = new byte[size * size];
            for (int y = 0; y < size; y++) fullWall[y * size + 4] = 1;
            Assert.IsFalse(GridPathfinder.TryFindPath(size, size, fullWall, 0, 0, 8, 0, true, path, out _));

            var open = new byte[size * size];
            Assert.IsTrue(GridPathfinder.TryFindPath(size, size, open, 0, 0, 8, 8, true, path, out cells));
            Assert.AreEqual(9, cells, "Diagonal open-grid path should have 9 cells");
        }
    }
}
