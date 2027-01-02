using System;
using System.Runtime.InteropServices;

namespace MobileRP.Native
{
    /// <summary>Selects which implementation NativeBridge uses. Auto is the game default.</summary>
    public enum NativeBackend
    {
        Auto = 0,
        Native = 1,
        Managed = 2
    }

    /// <summary>
    /// Single stable P/Invoke gateway for the optional Rust library
    /// (libmobilerp_native.so). Every method has an identical pure-C# fallback
    /// in NativeAlgorithms; if the library is missing, stale, or throws, the
    /// bridge silently switches to managed code so the game still runs.
    /// </summary>
    public static class NativeBridge
    {
        private static readonly object ProbeLock = new object();
        private static NativeBackend _backend = NativeBackend.Auto;
        private static bool _probed;
        private static bool _nativeUsable;
        private static string _detail = "not probed";

        private static long _nativeCalls;
        private static long _fallbackCalls;

        /// <summary>Backend requested by the caller. Reset with ResetBackend().</summary>
        public static NativeBackend Backend
        {
            get { return _backend; }
            set
            {
                lock (ProbeLock)
                {
                    _backend = value;
                    _probed = false;
                    _nativeUsable = false;
                    _detail = "not probed";
                }
            }
        }

        /// <summary>True when the native library loaded and reported ABI version 1.</summary>
        public static bool IsNativeAvailable
        {
            get
            {
                Probe();
                return _nativeUsable;
            }
        }

        public static string ActiveBackend
        {
            get { return IsNativeAvailable ? "rust" : "csharp"; }
        }

        public static string Detail
        {
            get
            {
                Probe();
                return _detail;
            }
        }

        public static long NativeCalls { get { return _nativeCalls; } }
        public static long FallbackCalls { get { return _fallbackCalls; } }

        public static void ResetStats()
        {
            _nativeCalls = 0;
            _fallbackCalls = 0;
        }

        public static void ResetBackend()
        {
            Backend = NativeBackend.Auto;
        }

        private static void Probe()
        {
            if (_probed) return;
            lock (ProbeLock)
            {
                if (_probed) return;
                bool usable = false;
                string detail;
                if (_backend == NativeBackend.Managed)
                {
                    detail = "managed backend forced";
                }
                else
                {
#if (UNITY_ANDROID && !UNITY_EDITOR) || MRP_NATIVE_HOST
                    try
                    {
                        uint version = NativeMethods.mrp_abi_version();
                        if (version == NativeAbi.AbiVersion)
                        {
                            usable = true;
                            detail = "mobilerp_native ABI " + version;
                        }
                        else
                        {
                            detail = "ABI mismatch: native=" + version + " expected=" + NativeAbi.AbiVersion;
                        }
                    }
                    catch (DllNotFoundException)
                    {
                        detail = "native library not found (using C# fallback)";
                    }
                    catch (EntryPointNotFoundException)
                    {
                        detail = "native entry point missing (using C# fallback)";
                    }
                    catch (BadImageFormatException)
                    {
                        detail = "native library architecture mismatch (using C# fallback)";
                    }
                    catch (Exception ex)
                    {
                        detail = "native probe failed: " + ex.GetType().Name + " (using C# fallback)";
                    }
#else
                    detail = "native backend is Android/host-only (using C# fallback)";
#endif
                    if (!usable && _backend == NativeBackend.Native)
                    {
                        throw new InvalidOperationException("Native backend requested but unavailable: " + detail);
                    }
                }
                _nativeUsable = usable;
                _detail = detail;
                _probed = true;
            }
        }

        /// <summary>Marks native as unusable after a runtime failure and remembers why.</summary>
        private static void DisableNative(string reason)
        {
            lock (ProbeLock)
            {
                _nativeUsable = false;
                _probed = true;
                _detail = reason;
            }
        }

        // ---------- NPC decision scoring ----------

        public static void ScoreNpcs(NpcScoreInput[] inputs, int count, float[] outScores)
        {
            if (inputs == null) throw new ArgumentNullException(nameof(inputs));
            if (outScores == null) throw new ArgumentNullException(nameof(outScores));
            if (count < 0 || count > inputs.Length) throw new ArgumentOutOfRangeException(nameof(count));
            if (outScores.Length < count * NativeAbi.ActionCount)
                throw new ArgumentException("outScores buffer too small", nameof(outScores));
#if (UNITY_ANDROID && !UNITY_EDITOR) || MRP_NATIVE_HOST
            if (IsNativeAvailable)
            {
                try
                {
                    int written = NativeMethods.mrp_score_npcs(inputs, count, outScores, outScores.Length);
                    if (written == count)
                    {
                        _nativeCalls++;
                        return;
                    }
                    DisableNative("mrp_score_npcs returned " + written);
                }
                catch (Exception ex)
                {
                    DisableNative("mrp_score_npcs failed: " + ex.GetType().Name);
                }
            }
#endif
            _fallbackCalls++;
            NativeAlgorithms.ScoreNpcs(inputs, count, outScores);
        }

        public static void ScoreNpc(ref NpcScoreInput input, float[] outScores)
        {
            if (outScores == null || outScores.Length < NativeAbi.ActionCount)
                throw new ArgumentException("outScores must hold at least 13 values", nameof(outScores));
            var inputs = new[] { input };
            ScoreNpcs(inputs, 1, outScores);
        }

        // ---------- Daily schedule updates ----------

        public static void UpdateSchedules(ScheduleInput[] inputs, int count, ScheduleOutput[] outputs)
        {
            if (inputs == null) throw new ArgumentNullException(nameof(inputs));
            if (outputs == null) throw new ArgumentNullException(nameof(outputs));
            if (count < 0 || count > inputs.Length || count > outputs.Length)
                throw new ArgumentOutOfRangeException(nameof(count));
#if (UNITY_ANDROID && !UNITY_EDITOR) || MRP_NATIVE_HOST
            if (IsNativeAvailable)
            {
                try
                {
                    int written = NativeMethods.mrp_update_schedules(inputs, count, outputs, outputs.Length);
                    if (written == count)
                    {
                        _nativeCalls++;
                        return;
                    }
                    DisableNative("mrp_update_schedules returned " + written);
                }
                catch (Exception ex)
                {
                    DisableNative("mrp_update_schedules failed: " + ex.GetType().Name);
                }
            }
#endif
            _fallbackCalls++;
            NativeAlgorithms.UpdateSchedules(inputs, count, outputs);
        }

        // ---------- Chunk load/unload planning ----------

        public static int PlanChunks(
            int playerX, int playerZ, int radius,
            int[] loadedXY, int loadedCount,
            int[] loadOutXY, int loadCapacity,
            int[] unloadOutXY, int unloadCapacity,
            out int loadCount, out int unloadCount)
        {
#if (UNITY_ANDROID && !UNITY_EDITOR) || MRP_NATIVE_HOST
            if (IsNativeAvailable)
            {
                try
                {
                    int code = NativeMethods.mrp_plan_chunks(
                        playerX, playerZ, radius,
                        loadedXY, loadedCount,
                        loadOutXY, loadCapacity,
                        unloadOutXY, unloadCapacity,
                        out loadCount, out unloadCount);
                    if (code >= 0)
                    {
                        _nativeCalls++;
                        return code;
                    }
                    // ABI/range errors are not fatal to the library; fall through to the
                    // managed implementation so behavior stays identical.
                }
                catch (Exception ex)
                {
                    DisableNative("mrp_plan_chunks failed: " + ex.GetType().Name);
                }
            }
#endif
            _fallbackCalls++;
            return NativeAlgorithms.PlanChunks(
                playerX, playerZ, radius,
                loadedXY, loadedCount,
                loadOutXY, loadCapacity,
                unloadOutXY, unloadCapacity,
                out loadCount, out unloadCount);
        }

        // ---------- Grid pathfinding ----------

        public static int FindPath(
            int width, int height, byte[] blocked, int blockedLen,
            int startX, int startY, int goalX, int goalY, bool allowDiagonal,
            int[] outPathXY, int outCapacity)
        {
#if (UNITY_ANDROID && !UNITY_EDITOR) || MRP_NATIVE_HOST
            if (IsNativeAvailable)
            {
                try
                {
                    int length = NativeMethods.mrp_astar(
                        width, height, blocked, blockedLen,
                        startX, startY, goalX, goalY, allowDiagonal ? 1 : 0,
                        outPathXY, outCapacity);
                    if (length >= 0)
                    {
                        _nativeCalls++;
                        return length;
                    }
                    if (length != NativeAbi.ErrNoPath && length != NativeAbi.ErrBuffer
                        && length != NativeAbi.ErrRange && length != NativeAbi.ErrNull)
                    {
                        DisableNative("mrp_astar returned " + length);
                    }
                    return length;
                }
                catch (Exception ex)
                {
                    DisableNative("mrp_astar failed: " + ex.GetType().Name);
                }
            }
#endif
            _fallbackCalls++;
            return NativeAlgorithms.FindPath(
                width, height, blocked, blockedLen,
                startX, startY, goalX, goalY, allowDiagonal,
                outPathXY, outCapacity);
        }
    }
}
