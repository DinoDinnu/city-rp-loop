using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Text;
using MobileRP.Native;

namespace MobileRP.Benchmarks
{
    /// <summary>
    /// Host benchmark for the four native-backed systems: NPC decision scoring,
    /// daily schedule updates, chunk load/unload planning, and grid A*.
    /// Runs the pure-C# fallback and the Rust library on the same machine and
    /// appends results to logs/perf.csv.
    ///
    /// Usage: dotnet run --project benchmarks/NativeBenchmark -c Release -- [--csv path]
    /// The native library must be resolvable as mobilerp_native (.so / .dll).
    /// </summary>
    internal static class Program
    {
        private const int NpcCount = 30;
        private const int ScoringIterations = 20000;
        private const int ScheduleIterations = 20000;
        private const int ChunkIterations = 10000;
        private const int PathIterations = 600;
        private const int PathGrid = 32;
        private const double KeepThreshold = 1.15; // 15% improvement required to keep Rust

        private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

        private static int Main(string[] args)
        {
            string csvPath = Path.Combine("logs", "perf.csv");
            for (int i = 0; i < args.Length - 1; i++)
            {
                if (args[i] == "--csv") csvPath = args[i + 1];
            }

            SetupWorkloads(out NpcScoreInput[] npcInputs, out float[] npcScores,
                out ScheduleInput[] schedInputs, out ScheduleOutput[] schedOutputs,
                out int[] loadedXY, out int loadedCount, out int[] loadOut, out int[] unloadOut,
                out byte[] grid, out int[] pathOut, out int pathCells);

            var rows = new System.Collections.Generic.List<Row>();
            string host = Environment.OSVersion.Platform + "/" + System.Runtime.InteropServices.RuntimeInformation.OSArchitecture
                + " " + Environment.ProcessorCount + "cpu " + System.Runtime.InteropServices.RuntimeInformation.FrameworkDescription;

            // Managed baseline
            NativeBridge.ResetStats();
            NativeBridge.Backend = NativeBackend.Managed;
            double mgrNpc = Time(() =>
            {
                for (int i = 0; i < ScoringIterations; i++)
                    NativeBridge.ScoreNpcs(npcInputs, NpcCount, npcScores);
            }, 3);
            double mgrSched = Time(() =>
            {
                for (int i = 0; i < ScheduleIterations; i++)
                    NativeBridge.UpdateSchedules(schedInputs, NpcCount, schedOutputs);
            }, 3);
            double mgrChunk = Time(() =>
            {
                for (int i = 0; i < ChunkIterations; i++)
                    NativeBridge.PlanChunks(7, -3, 2, loadedXY, loadedCount, loadOut, 25, unloadOut, loadedCount,
                        out _, out _);
            }, 3);
            double mgrPath = Time(() =>
            {
                for (int i = 0; i < PathIterations; i++)
                    NativeBridge.FindPath(PathGrid, PathGrid, grid, grid.Length, 0, 0, PathGrid - 1, PathGrid - 1,
                        true, pathOut, pathOut.Length / 2);
            }, 3);
            long managedCalls = NativeBridge.FallbackCalls;

            // Native
            NativeBridge.Backend = NativeBackend.Native;
            bool nativeAvailable = NativeBridge.IsNativeAvailable;
            double rustNpc = double.NaN, rustSched = double.NaN, rustChunk = double.NaN, rustPath = double.NaN;
            long nativeCalls = 0;
            if (nativeAvailable)
            {
                rustNpc = Time(() =>
                {
                    for (int i = 0; i < ScoringIterations; i++)
                        NativeBridge.ScoreNpcs(npcInputs, NpcCount, npcScores);
                }, 3);
                rustSched = Time(() =>
                {
                    for (int i = 0; i < ScheduleIterations; i++)
                        NativeBridge.UpdateSchedules(schedInputs, NpcCount, schedOutputs);
                }, 3);
                rustChunk = Time(() =>
                {
                    for (int i = 0; i < ChunkIterations; i++)
                        NativeBridge.PlanChunks(7, -3, 2, loadedXY, loadedCount, loadOut, 25, unloadOut, loadedCount,
                            out _, out _);
                }, 3);
                rustPath = Time(() =>
                {
                    for (int i = 0; i < PathIterations; i++)
                        NativeBridge.FindPath(PathGrid, PathGrid, grid, grid.Length, 0, 0, PathGrid - 1, PathGrid - 1,
                            true, pathOut, pathOut.Length / 2);
                }, 3);
                nativeCalls = NativeBridge.NativeCalls;
            }

            string parityError = null;
            if (nativeAvailable)
            {
                parityError = CheckParity(npcInputs, npcScores, schedInputs, schedOutputs,
                    loadedXY, loadedCount, loadOut, unloadOut, grid, pathOut);
                if (parityError != null)
                {
                    Console.Error.WriteLine("PARITY FAILED: " + parityError);
                    return 2;
                }
                Console.WriteLine("parity: rust and csharp outputs match");
            }

            string stamp = DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ssZ", Inv);
            string note = nativeAvailable
                ? "host benchmark (not a cheap Android device); R3 device rerun required"
                : "native library unavailable on host; only managed baseline recorded";
            AddSystem(rows, stamp, "npc_scoring", "30 NPC batch x 13 actions", ScoringIterations, mgrNpc, rustNpc, nativeAvailable, note);
            AddSystem(rows, stamp, "schedule_update", "30 NPC daily schedule batch", ScheduleIterations, mgrSched, rustSched, nativeAvailable, note);
            AddSystem(rows, stamp, "chunk_planning", "radius 2 (25 chunks), 3 loaded", ChunkIterations, mgrChunk, rustChunk, nativeAvailable, note);
            AddSystem(rows, stamp, "grid_astar", "32x32 grid, diagonal, walls", PathIterations, mgrPath, rustPath, nativeAvailable, note);

            WriteCsv(csvPath, rows);

            Console.WriteLine($"host: {host}");
            Console.WriteLine($"native available: {nativeAvailable} ({NativeBridge.Detail})");
            Console.WriteLine($"calls: managed={managedCalls} native={nativeCalls}");
            Console.WriteLine($"csv: {Path.GetFullPath(csvPath)}");
            foreach (var row in rows)
            {
                Console.WriteLine(string.Format(Inv,
                    "{0,-16} {1,-7} us/op={2,10:F3} speedup={3,7:F2}x keep={4}",
                    row.System, row.Backend, row.UsPerOp, row.Speedup, row.KeepNative));
            }
            return 0;
        }

        private static string CheckParity(
            NpcScoreInput[] npcInputs, float[] npcScores,
            ScheduleInput[] schedInputs, ScheduleOutput[] schedOutputs,
            int[] loadedXY, int loadedCount, int[] loadOut, int[] unloadOut,
            byte[] grid, int[] pathOut)
        {
            float[] managedScores = new float[npcScores.Length];
            float[] nativeScores = new float[npcScores.Length];
            ScheduleOutput[] managedSched = new ScheduleOutput[schedOutputs.Length];
            ScheduleOutput[] nativeSched = new ScheduleOutput[schedOutputs.Length];
            int[] managedLoad = new int[loadOut.Length];
            int[] nativeLoad = new int[loadOut.Length];
            int[] managedUnload = new int[unloadOut.Length];
            int[] nativeUnload = new int[unloadOut.Length];
            int[] managedPath = new int[pathOut.Length];
            int[] nativePath = new int[pathOut.Length];

            NativeBridge.Backend = NativeBackend.Managed;
            NativeBridge.ScoreNpcs(npcInputs, NpcCount, managedScores);
            NativeBridge.UpdateSchedules(schedInputs, NpcCount, managedSched);
            NativeBridge.PlanChunks(7, -3, 2, loadedXY, loadedCount, managedLoad, 25, managedUnload, loadedCount,
                out int mLoadCount, out int mUnloadCount);
            int mPathLen = NativeBridge.FindPath(PathGrid, PathGrid, grid, grid.Length, 0, 0, PathGrid - 1, PathGrid - 1,
                true, managedPath, managedPath.Length / 2);

            NativeBridge.Backend = NativeBackend.Native;
            NativeBridge.ScoreNpcs(npcInputs, NpcCount, nativeScores);
            NativeBridge.UpdateSchedules(schedInputs, NpcCount, nativeSched);
            NativeBridge.PlanChunks(7, -3, 2, loadedXY, loadedCount, nativeLoad, 25, nativeUnload, loadedCount,
                out int nLoadCount, out int nUnloadCount);
            int nPathLen = NativeBridge.FindPath(PathGrid, PathGrid, grid, grid.Length, 0, 0, PathGrid - 1, PathGrid - 1,
                true, nativePath, nativePath.Length / 2);

            for (int i = 0; i < managedScores.Length; i++)
                if (Math.Abs(managedScores[i] - nativeScores[i]) > 1e-6f)
                    return $"npc_scores[{i}] managed={managedScores[i]} native={nativeScores[i]}";
            for (int i = 0; i < managedSched.Length; i++)
            {
                if (managedSched[i].index != nativeSched[i].index
                    || managedSched[i].activity != nativeSched[i].activity
                    || managedSched[i].entryCount != nativeSched[i].entryCount
                    || Math.Abs(managedSched[i].targetX - nativeSched[i].targetX) > 1e-4f
                    || Math.Abs(managedSched[i].targetZ - nativeSched[i].targetZ) > 1e-4f)
                    return $"schedule[{i}] differs";
            }
            if (mLoadCount != nLoadCount || mUnloadCount != nUnloadCount)
                return $"chunk counts managed=({mLoadCount},{mUnloadCount}) native=({nLoadCount},{nUnloadCount})";
            for (int i = 0; i < mLoadCount * 2; i++)
                if (managedLoad[i] != nativeLoad[i]) return $"chunk load[{i}] differs";
            for (int i = 0; i < mUnloadCount * 2; i++)
                if (managedUnload[i] != nativeUnload[i]) return $"chunk unload[{i}] differs";
            if (mPathLen != nPathLen) return $"path length managed={mPathLen} native={nPathLen}";
            for (int i = 0; i < mPathLen * 2; i++)
                if (managedPath[i] != nativePath[i]) return $"path[{i}] differs";
            return null;
        }

        private static void AddSystem(
            System.Collections.Generic.List<Row> rows, string stamp, string system, string workload,
            int iterations, double managedMs, double rustMs, bool nativeAvailable, string note)
        {
            double managedUs = managedMs * 1000.0 / iterations;
            rows.Add(new Row
            {
                Timestamp = stamp, System = system, Backend = "csharp", Iterations = iterations,
                TotalMs = managedMs, UsPerOp = managedUs, Speedup = 1.0, KeepNative = "baseline",
                Workload = workload, Note = note
            });
            if (!nativeAvailable) return;
            double rustUs = rustMs * 1000.0 / iterations;
            double speedup = managedUs / Math.Max(rustUs, 1e-9);
            rows.Add(new Row
            {
                Timestamp = stamp, System = system, Backend = "rust", Iterations = iterations,
                TotalMs = rustMs, UsPerOp = rustUs, Speedup = speedup,
                KeepNative = speedup >= KeepThreshold ? "yes" : "no",
                Workload = workload,
                Note = note + "; keep Rust only if speedup >= 1.15x"
            });
        }

        private static void WriteCsv(string path, System.Collections.Generic.List<Row> rows)
        {
            string full = Path.GetFullPath(path);
            string directory = Path.GetDirectoryName(full);
            if (!string.IsNullOrEmpty(directory)) Directory.CreateDirectory(directory);
            bool exists = File.Exists(full) && new FileInfo(full).Length > 0;
            using (var writer = new StreamWriter(full, append: true, new UTF8Encoding(false)))
            {
                writer.NewLine = "\n";
                if (!exists)
                {
                    writer.WriteLine("timestamp,system,backend,workload,iterations,total_ms,us_per_op,speedup_vs_csharp,keep_native,note");
                }
                foreach (var r in rows)
                {
                    writer.WriteLine(string.Join(",",
                        r.Timestamp, r.System, r.Backend, Quote(r.Workload),
                        r.Iterations.ToString(Inv), r.TotalMs.ToString("F3", Inv),
                        r.UsPerOp.ToString("F3", Inv), r.Speedup.ToString("F3", Inv),
                        r.KeepNative, Quote(r.Note)));
                }
            }
        }

        private static string Quote(string value)
        {
            return "\"" + (value ?? "").Replace("\"", "\"\"") + "\"";
        }

        private static double Time(Action action, int repeats)
        {
            double best = double.MaxValue;
            for (int r = 0; r < repeats; r++)
            {
                var sw = Stopwatch.StartNew();
                action();
                sw.Stop();
                best = Math.Min(best, sw.Elapsed.TotalMilliseconds);
            }
            return best;
        }

        private static void SetupWorkloads(
            out NpcScoreInput[] npcInputs, out float[] npcScores,
            out ScheduleInput[] schedInputs, out ScheduleOutput[] schedOutputs,
            out int[] loadedXY, out int loadedCount, out int[] loadOut, out int[] unloadOut,
            out byte[] grid, out int[] pathOut, out int pathCells)
        {
            npcInputs = new NpcScoreInput[NpcCount];
            for (int i = 0; i < NpcCount; i++)
            {
                npcInputs[i] = new NpcScoreInput
                {
                    hunger = 15f + (i * 7) % 80,
                    energy = 20f + (i * 11) % 75,
                    social = 10f + (i * 13) % 85,
                    extraversion = ((i * 17) % 100) / 100f,
                    honesty = ((i * 19) % 100) / 100f,
                    bravery = ((i * 23) % 100) / 100f,
                    curiosity = ((i * 29) % 100) / 100f,
                    hour = 6f + (i % 16),
                    mood = i % 7,
                    job = i % 2
                };
            }
            npcScores = new float[NpcCount * NativeAbi.ActionCount];

            schedInputs = new ScheduleInput[NpcCount];
            for (int i = 0; i < NpcCount; i++)
            {
                schedInputs[i] = new ScheduleInput
                {
                    hour = (i * 0.8f) % 24f,
                    homeX = i * 3f, homeZ = -i * 2f,
                    workX = i * 5f + 10f, workZ = i * 4f,
                    job = i % 2
                };
            }
            schedOutputs = new ScheduleOutput[NpcCount];

            loadedCount = 3;
            loadedXY = new[] { 7, -3, 8, -3, 20, 20 };
            loadOut = new int[25 * 2];
            unloadOut = new int[loadedCount * 2];

            grid = new byte[PathGrid * PathGrid];
            for (int y = 0; y < PathGrid; y++)
            {
                for (int x = 0; x < PathGrid; x++)
                {
                    if ((x % 7 == 3 && x <= 24 && y < 28) ||
                        ((y == 10 || y == 20) && x >= 5 && x <= 27))
                        grid[y * PathGrid + x] = 1;
                }
            }
            pathOut = new int[PathGrid * PathGrid * 2];
            pathCells = 0;
            int len = NativeAlgorithms.FindPath(PathGrid, PathGrid, grid, grid.Length, 0, 0, PathGrid - 1, PathGrid - 1,
                true, pathOut, pathOut.Length / 2);
            if (len <= 0) throw new InvalidOperationException("Benchmark path grid has no route: " + len);
            pathCells = len;
        }

        private sealed class Row
        {
            public string Timestamp, System, Backend, Workload, KeepNative, Note;
            public int Iterations;
            public double TotalMs, UsPerOp, Speedup;
        }
    }
}
