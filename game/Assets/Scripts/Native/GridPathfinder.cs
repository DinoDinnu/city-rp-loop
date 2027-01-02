namespace MobileRP.Native
{
    /// <summary>
    /// Grid A* service for NPC/vehicle routing. Calls the Rust implementation
    /// when available and otherwise the identical deterministic C# fallback.
    /// The blocked grid uses index y * width + x; 0 = walkable, non-zero = wall.
    /// </summary>
    public static class GridPathfinder
    {
        public static bool TryFindPath(
            int width, int height, byte[] blocked,
            int startX, int startY, int goalX, int goalY, bool allowDiagonal,
            int[] outPathXY, out int pathCellCount)
        {
            pathCellCount = 0;
            if (outPathXY == null)
            {
                return false;
            }
            int blockedLen = blocked != null ? blocked.Length : 0;
            int length = NativeBridge.FindPath(
                width, height, blocked, blockedLen,
                startX, startY, goalX, goalY, allowDiagonal,
                outPathXY, outPathXY.Length / 2);
            if (length < 0)
            {
                return false;
            }
            pathCellCount = length;
            return true;
        }
    }
}
