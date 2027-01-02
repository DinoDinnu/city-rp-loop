using System;
using System.Diagnostics;
using System.IO;
using System.Text;
using UnityEngine;
using Debug = UnityEngine.Debug;

namespace MobileRP.Native
{
    /// <summary>
    /// On-device benchmark harness for R3: measures frame-time cost of each
    /// Rust-backed system against the pure-C# fallback and writes a CSV to
    /// Application.persistentDataPath/perf_device.csv.
    ///
    /// It only runs when explicitly requested (PlayerPrefs flag
    /// "mrp_run_device_benchmark" = 1 or a component calling RunAndWrite()),
    /// so it adds no cost to normal gameplay.
    /// </summary>
    public sealed class NativeDeviceBenchmark : MonoBehaviour
    {
        private const int NpcCount = 30;
        private const int Iterations = 4000;

        public static string RunAndWrite()
        {
            string path = Path.Combine(Application.persistentDataPath, "perf_device.csv");
            var sb = new StringBuilder();
            sb.AppendLine("timestamp,system,backend,iterations,total_ms,us_per_op,speedup_vs_csharp,keep_native,note");
            string stamp = DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ssZ");

            string device = SystemInfo.deviceModel + " " + SystemInfo.processorType + " " + SystemInfo.systemMemorySize + "MB";
            string note = "on-device " + device.Replace(",", ";");

            float[] npcScores = new float[NpcCount * NativeAbi.ActionCount];
            NpcScoreInput[] npcInputs = new NpcScoreInput[NpcCount];
            for (int i = 0; i < NpcCount; i++)
            {
                npcInputs[i] = new NpcScoreInput
                {
                    hunger = 15f + (i * 7) % 80, energy = 20f + (i * 11) % 75,
                    social = 10f + (i * 13) % 85, extraversion = ((i * 17) % 100) / 100f,
                    honesty = ((i * 19) % 100) / 100f, bravery = ((i * 23) % 100) / 100f,
                    curiosity = ((i * 29) % 100) / 100f, hour = 6f + (i % 16),
                    mood = i % 7, job = i % 2
                };
            }
            ScheduleInput[] schedIn = new ScheduleInput[NpcCount];
            ScheduleOutput[] schedOut = new ScheduleOutput[NpcCount];
            for (int i = 0; i < NpcCount; i++)
            {
                schedIn[i] = new ScheduleInput
                {
                    hour = (i * 0.8f) % 24f, homeX = i * 3f, homeZ = -i * 2f,
                    workX = i * 5f + 10f, workZ = i * 4f, job = i % 2
                };
            }
            int[] loaded = { 7, -3, 8, -3, 20, 20 };
            int[] loadOut = new int[25 * 2];
            int[] unloadOut = new int[3 * 2];
            byte[] grid = new byte[32 * 32];
            for (int y = 0; y < 32; y++)
                for (int x = 0; x < 32; x++)
                    if ((x % 7 == 3 && x <= 24 && y < 28) ||
                        ((y == 10 || y == 20) && x >= 5 && x <= 27)) grid[y * 32 + x] = 1;
            int[] pathOut = new int[32 * 32 * 2];

            string[] systems = { "npc_scoring", "schedule_update", "chunk_planning", "grid_astar" };
            Action<int> run = index =>
            {
                switch (index)
                {
                    case 0:
                        for (int i = 0; i < Iterations; i++) NativeBridge.ScoreNpcs(npcInputs, NpcCount, npcScores);
                        break;
                    case 1:
                        for (int i = 0; i < Iterations; i++) NativeBridge.UpdateSchedules(schedIn, NpcCount, schedOut);
                        break;
                    case 2:
                        for (int i = 0; i < Iterations; i++)
                            NativeBridge.PlanChunks(7, -3, 2, loaded, 3, loadOut, 25, unloadOut, 3, out _, out _);
                        break;
                    default:
                        for (int i = 0; i < Iterations; i++)
                            NativeBridge.FindPath(32, 32, grid, grid.Length, 0, 0, 31, 31, true, pathOut, pathOut.Length / 2);
                        break;
                }
            };

            for (int s = 0; s < systems.Length; s++)
            {
                NativeBridge.Backend = NativeBackend.Managed;
                double managedMs = Measure(() => run(s));
                NativeBridge.Backend = NativeBackend.Native;
                bool nativeOk = NativeBridge.IsNativeAvailable;
                double nativeMs = nativeOk ? Measure(() => run(s)) : double.NaN;
                double managedUs = managedMs * 1000.0 / Iterations;
                sb.AppendLine(string.Format(System.Globalization.CultureInfo.InvariantCulture,
                    "{0},{1},csharp,{2},{3:F3},{4:F3},1.000,baseline,\"{5}\"",
                    stamp, systems[s], Iterations, managedMs, managedUs, note));
                if (nativeOk)
                {
                    double nativeUs = nativeMs * 1000.0 / Iterations;
                    double speedup = managedUs / Math.Max(nativeUs, 1e-9);
                    string keep = speedup >= 1.15 ? "yes" : "no";
                    sb.AppendLine(string.Format(System.Globalization.CultureInfo.InvariantCulture,
                        "{0},{1},rust,{2},{3:F3},{4:F3},{5:F3},{6},\"{7}\"",
                        stamp, systems[s], Iterations, nativeMs, nativeUs, speedup, keep, note));
                }
            }
            NativeBridge.ResetBackend();
            File.WriteAllText(path, sb.ToString(), new UTF8Encoding(false));
            UnityEngine.Debug.Log("[MobileRP] Device benchmark written: " + path + "\n" + sb);
            return path;
        }

        private static double Measure(Action action)
        {
            // Warm up once so JIT / page cache effects do not skew the result.
            action();
            double best = double.MaxValue;
            for (int r = 0; r < 3; r++)
            {
                var sw = Stopwatch.StartNew();
                action();
                sw.Stop();
                if (sw.Elapsed.TotalMilliseconds < best) best = sw.Elapsed.TotalMilliseconds;
            }
            return best;
        }
    }
}

