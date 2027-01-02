using System.Runtime.InteropServices;

namespace MobileRP.Native
{
    /// <summary>
    /// Raw P/Invoke declarations for native/src/lib.rs. Do not call these
    /// directly from gameplay code: use NativeBridge so the C# fallback runs
    /// when the library is absent.
    /// </summary>
    internal static class NativeMethods
    {
        private const string Library = NativeAbi.LibraryName;

        [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
        internal static extern uint mrp_abi_version();

        [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
        internal static extern int mrp_score_npcs(
            [In] NpcScoreInput[] inputs,
            int count,
            [Out] float[] outScores,
            int outCapacity);

        [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
        internal static extern int mrp_update_schedules(
            [In] ScheduleInput[] inputs,
            int count,
            [Out] ScheduleOutput[] outputs,
            int outCapacity);

        [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
        internal static extern int mrp_plan_chunks(
            int playerX,
            int playerZ,
            int radius,
            [In] int[] loadedXY,
            int loadedCount,
            [Out] int[] loadOutXY,
            int loadCapacity,
            [Out] int[] unloadOutXY,
            int unloadCapacity,
            out int outLoadCount,
            out int outUnloadCount);

        [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
        internal static extern int mrp_astar(
            int width,
            int height,
            [In] byte[] blocked,
            int blockedLen,
            int startX,
            int startY,
            int goalX,
            int goalY,
            int allowDiagonal,
            [Out] int[] outPathXY,
            int outCapacity);
    }
}
