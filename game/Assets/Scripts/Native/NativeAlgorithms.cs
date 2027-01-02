using System;
using System.Collections.Generic;

namespace MobileRP.Native
{
    /// <summary>
    /// Pure C# implementations of every native helper. This file has no
    /// UnityEngine dependency so it is also compiled into the host benchmark
    /// and is always the fallback whenever the native library is missing.
    /// </summary>
    public static class NativeAlgorithms
    {
        public static void ScoreNpc(ref NpcScoreInput input, float[] outScores)
        {
            if (outScores == null || outScores.Length < NativeAbi.ActionCount)
                throw new ArgumentException("outScores must hold at least 13 values", nameof(outScores));

            float workStart = input.job == NativeAbi.JobTaxiDriver ? 6f : 9f;
            float workEnd = workStart + 8f;
            bool isWorkTime = input.hour >= workStart && input.hour < workEnd;

            outScores[0] = input.social < 30f ? 0.3f : 0.1f;                                            // Walk
            outScores[1] = input.energy < 40f ? 0.5f : 0.05f;                                           // Sit
            outScores[2] = isWorkTime ? 0.8f : 0f;                                                      // Work
            outScores[3] = input.hunger < 30f && !isWorkTime ? 0.6f : 0.1f;                             // Shop
            outScores[4] = input.social < 40f && input.extraversion > 0.5f ? 0.4f : 0.1f;              // Talk
            outScores[5] = input.hunger < 25f ? 0.9f : 0f;                                              // Eat
            outScores[6] = input.job == NativeAbi.JobTaxiDriver && isWorkTime ? 0.7f : 0f;              // Drive
            outScores[7] = input.mood == NativeAbi.MoodScared ? 0.95f : 0f;                             // Flee
            outScores[8] = input.mood == NativeAbi.MoodScared && input.honesty > 0.6f ? 0.7f : 0f;      // CallPolice
            outScores[9] = input.mood == NativeAbi.MoodAngry && input.bravery > 0.7f ? 0.6f : 0f;       // Fight
            outScores[10] = input.mood == NativeAbi.MoodAnnoyed ? 0.5f : 0f;                            // Complain
            outScores[11] = input.mood == NativeAbi.MoodHappy && input.extraversion > 0.5f ? 0.3f : 0f; // Laugh
            outScores[12] = input.social < 50f && input.curiosity > 0.5f ? 0.35f : 0f;                  // Gossip
        }

        public static void ScoreNpcs(NpcScoreInput[] inputs, int count, float[] outScores)
        {
            if (inputs == null) throw new ArgumentNullException(nameof(inputs));
            if (outScores == null) throw new ArgumentNullException(nameof(outScores));
            if (count < 0 || count > inputs.Length) throw new ArgumentOutOfRangeException(nameof(count));
            if (outScores.Length < count * NativeAbi.ActionCount)
                throw new ArgumentException("outScores buffer too small", nameof(outScores));
            for (int i = 0; i < count; i++)
            {
                int offset = i * NativeAbi.ActionCount;
                NpcScoreInput input = inputs[i];
                // Write directly into the output slice to avoid per-NPC allocations.
                float workStart = input.job == NativeAbi.JobTaxiDriver ? 6f : 9f;
                float workEnd = workStart + 8f;
                bool isWorkTime = input.hour >= workStart && input.hour < workEnd;
                outScores[offset] = input.social < 30f ? 0.3f : 0.1f;
                outScores[offset + 1] = input.energy < 40f ? 0.5f : 0.05f;
                outScores[offset + 2] = isWorkTime ? 0.8f : 0f;
                outScores[offset + 3] = input.hunger < 30f && !isWorkTime ? 0.6f : 0.1f;
                outScores[offset + 4] = input.social < 40f && input.extraversion > 0.5f ? 0.4f : 0.1f;
                outScores[offset + 5] = input.hunger < 25f ? 0.9f : 0f;
                outScores[offset + 6] = input.job == NativeAbi.JobTaxiDriver && isWorkTime ? 0.7f : 0f;
                outScores[offset + 7] = input.mood == NativeAbi.MoodScared ? 0.95f : 0f;
                outScores[offset + 8] = input.mood == NativeAbi.MoodScared && input.honesty > 0.6f ? 0.7f : 0f;
                outScores[offset + 9] = input.mood == NativeAbi.MoodAngry && input.bravery > 0.7f ? 0.6f : 0f;
                outScores[offset + 10] = input.mood == NativeAbi.MoodAnnoyed ? 0.5f : 0f;
                outScores[offset + 11] = input.mood == NativeAbi.MoodHappy && input.extraversion > 0.5f ? 0.3f : 0f;
                outScores[offset + 12] = input.social < 50f && input.curiosity > 0.5f ? 0.35f : 0f;
            }
        }

        private static float WrapHour(float hour)
        {
            float wrapped = hour % 24f;
            return wrapped < 0f ? wrapped + 24f : wrapped;
        }

        private static void ScheduleEntry(int index, float workStart, ScheduleInput input,
            out float start, out float end, out int activity, out float x, out float z)
        {
            float workEnd = workStart + 8f;
            switch (index)
            {
                case 0: start = 0f; end = 7f; activity = NativeAbi.ActivitySleep; x = input.homeX; z = input.homeZ; break;
                case 1: start = 7f; end = workStart; activity = NativeAbi.ActivityEat; x = input.homeX; z = input.homeZ; break;
                case 2: start = workStart; end = workEnd; activity = NativeAbi.ActivityWork; x = input.workX; z = input.workZ; break;
                case 3: start = workEnd; end = workEnd + 2f; activity = NativeAbi.ActivityShop; x = input.workX; z = input.workZ; break;
                case 4: start = workEnd + 2f; end = 22f; activity = NativeAbi.ActivitySocial; x = input.homeX; z = input.homeZ; break;
                default: start = 22f; end = 24f; activity = NativeAbi.ActivitySleep; x = input.homeX; z = input.homeZ; break;
            }
        }

        public static ScheduleOutput UpdateSchedule(ref ScheduleInput input)
        {
            float hour = WrapHour(input.hour);
            float workStart = input.job == NativeAbi.JobTaxiDriver ? 6f : 9f;
            int chosen = 0;
            for (int i = 0; i < NativeAbi.ScheduleEntryCount; i++)
            {
                float start, end, x, z;
                int activity;
                ScheduleEntry(i, workStart, input, out start, out end, out activity, out x, out z);
                // Later entries win when early entries overlap (e.g. taxi work
                // starts at 6 while the generic 0-7 sleep block also covers it).
                if (hour >= start && hour < end)
                {
                    chosen = i;
                }
            }
            float cstart, cend, cx, cz;
            int cactivity;
            ScheduleEntry(chosen, workStart, input, out cstart, out cend, out cactivity, out cx, out cz);
            return new ScheduleOutput
            {
                index = chosen,
                activity = cactivity,
                targetX = cx,
                targetZ = cz,
                entryCount = NativeAbi.ScheduleEntryCount
            };
        }

        public static void UpdateSchedules(ScheduleInput[] inputs, int count, ScheduleOutput[] outputs)
        {
            if (inputs == null) throw new ArgumentNullException(nameof(inputs));
            if (outputs == null) throw new ArgumentNullException(nameof(outputs));
            if (count < 0 || count > inputs.Length || count > outputs.Length)
                throw new ArgumentOutOfRangeException(nameof(count));
            for (int i = 0; i < count; i++)
            {
                ScheduleInput input = inputs[i];
                outputs[i] = UpdateSchedule(ref input);
            }
        }

        private static bool IsLoaded(int[] loadedXY, int loadedCount, int x, int z)
        {
            for (int i = 0; i < loadedCount; i++)
            {
                if (loadedXY[i * 2] == x && loadedXY[i * 2 + 1] == z) return true;
            }
            return false;
        }

        /// <summary>
        /// Pure C# chunk planner. Returns 0 on success or a negative ABI error code.
        /// Output arrays hold interleaved x,z pairs; counts are in chunks (pairs).
        /// </summary>
        public static int PlanChunks(
            int playerX, int playerZ, int radius,
            int[] loadedXY, int loadedCount,
            int[] loadOutXY, int loadCapacity,
            int[] unloadOutXY, int unloadCapacity,
            out int loadCount, out int unloadCount)
        {
            loadCount = 0;
            unloadCount = 0;
            if (radius < 0 || radius > 64) return NativeAbi.ErrRange;
            if (Math.Abs((long)playerX) > 10_000_000L || Math.Abs((long)playerZ) > 10_000_000L)
                return NativeAbi.ErrRange;
            if (loadedCount < 0 || loadCapacity < 0 || unloadCapacity < 0) return NativeAbi.ErrRange;
            if (loadedCount > 0 && loadedXY == null) return NativeAbi.ErrNull;

            int lc = 0;
            for (int dx = -radius; dx <= radius; dx++)
            {
                for (int dz = -radius; dz <= radius; dz++)
                {
                    int cx = playerX + dx;
                    int cz = playerZ + dz;
                    if (loadedCount > 0 && IsLoaded(loadedXY, loadedCount, cx, cz)) continue;
                    if (lc >= loadCapacity) return NativeAbi.ErrBuffer;
                    if (loadOutXY == null) return NativeAbi.ErrNull;
                    loadOutXY[lc * 2] = cx;
                    loadOutXY[lc * 2 + 1] = cz;
                    lc++;
                }
            }
            int uc = 0;
            for (int i = 0; i < loadedCount; i++)
            {
                int cx = loadedXY[i * 2];
                int cz = loadedXY[i * 2 + 1];
                if (Math.Abs(cx - playerX) <= radius && Math.Abs(cz - playerZ) <= radius) continue;
                if (uc >= unloadCapacity) return NativeAbi.ErrBuffer;
                if (unloadOutXY == null) return NativeAbi.ErrNull;
                unloadOutXY[uc * 2] = cx;
                unloadOutXY[uc * 2 + 1] = cz;
                uc++;
            }
            loadCount = lc;
            unloadCount = uc;
            return 0;
        }

        private struct OpenNode
        {
            public int f, h, x, y, g;
        }

        private sealed class MinHeap
        {
            private OpenNode[] _items = new OpenNode[64];
            public int Count;

            private static bool Less(in OpenNode a, in OpenNode b)
            {
                if (a.f != b.f) return a.f < b.f;
                if (a.h != b.h) return a.h < b.h;
                if (a.y != b.y) return a.y < b.y;
                return a.x < b.x;
            }

            public void Push(OpenNode node)
            {
                if (Count == _items.Length) Array.Resize(ref _items, _items.Length * 2);
                int i = Count++;
                _items[i] = node;
                while (i > 0)
                {
                    int parent = (i - 1) >> 1;
                    if (!Less(_items[i], _items[parent])) break;
                    OpenNode tmp = _items[parent];
                    _items[parent] = _items[i];
                    _items[i] = tmp;
                    i = parent;
                }
            }

            public OpenNode Pop()
            {
                OpenNode result = _items[0];
                Count--;
                if (Count > 0)
                {
                    _items[0] = _items[Count];
                    int i = 0;
                    while (true)
                    {
                        int left = (i << 1) + 1;
                        if (left >= Count) break;
                        int right = left + 1;
                        int smallest = left;
                        if (right < Count && Less(_items[right], _items[left])) smallest = right;
                        if (!Less(_items[smallest], _items[i])) break;
                        OpenNode tmp = _items[i];
                        _items[i] = _items[smallest];
                        _items[smallest] = tmp;
                        i = smallest;
                    }
                }
                return result;
            }
        }

        private static int Heuristic(int dx, int dy)
        {
            int ax = dx < 0 ? -dx : dx;
            int ay = dy < 0 ? -dy : dy;
            int max = ax >= ay ? ax : ay;
            int min = ax >= ay ? ay : ax;
            return 10 * max + 4 * min;
        }

        private static readonly int[] DirX = { 1, 0, -1, 0, 1, -1, -1, 1 };
        private static readonly int[] DirY = { 0, 1, 0, -1, 1, 1, -1, -1 };
        private static readonly int[] DirCost = { 10, 10, 10, 10, 14, 14, 14, 14 };

        /// <summary>
        /// Pure C# A* matching native mrp_astar. Returns path length (cells) &gt;= 0,
        /// or a negative ABI error code. outPathXY is filled with x,y pairs.
        /// </summary>
        public static int FindPath(
            int width, int height, byte[] blocked, int blockedLen,
            int startX, int startY, int goalX, int goalY, bool allowDiagonal,
            int[] outPathXY, int outCapacity)
        {
            if (blocked == null || outPathXY == null) return NativeAbi.ErrNull;
            if (width <= 0 || height <= 0 || width > 4096 || height > 4096 ||
                blockedLen < 0 || outCapacity < 0) return NativeAbi.ErrRange;
            long totalLong = (long)width * height;
            if (totalLong > int.MaxValue || totalLong != blockedLen) return NativeAbi.ErrRange;
            if (startX < 0 || startY < 0 || goalX < 0 || goalY < 0 ||
                startX >= width || startY >= height || goalX >= width || goalY >= height)
                return NativeAbi.ErrRange;
            int total = (int)totalLong;
            int startIdx = startY * width + startX;
            int goalIdx = goalY * width + goalX;
            if (blocked[startIdx] != 0 || blocked[goalIdx] != 0) return NativeAbi.ErrNoPath;
            if (startIdx == goalIdx)
            {
                if (outCapacity < 1) return NativeAbi.ErrBuffer;
                outPathXY[0] = startX;
                outPathXY[1] = startY;
                return 1;
            }

            int[] gScores = new int[total];
            int[] cameFrom = new int[total];
            for (int i = 0; i < total; i++)
            {
                gScores[i] = int.MaxValue;
                cameFrom[i] = -1;
            }
            var heap = new MinHeap();
            gScores[startIdx] = 0;
            int h0 = Heuristic(goalX - startX, goalY - startY);
            heap.Push(new OpenNode { f = h0, h = h0, x = startX, y = startY, g = 0 });
            int dirCount = allowDiagonal ? 8 : 4;

            while (heap.Count > 0)
            {
                OpenNode node = heap.Pop();
                int idx = node.y * width + node.x;
                if (node.g > gScores[idx]) continue;
                if (idx == goalIdx)
                {
                    int length = 0;
                    int current = goalIdx;
                    while (true)
                    {
                        length++;
                        if (current == startIdx) break;
                        int prev = cameFrom[current];
                        if (prev < 0) return NativeAbi.ErrNoPath;
                        current = prev;
                    }
                    if (length > outCapacity) return NativeAbi.ErrBuffer;
                    current = goalIdx;
                    for (int i = length - 1; i >= 0; i--)
                    {
                        outPathXY[i * 2] = current % width;
                        outPathXY[i * 2 + 1] = current / width;
                        current = cameFrom[current];
                    }
                    return length;
                }
                for (int d = 0; d < dirCount; d++)
                {
                    int dx = DirX[d];
                    int dy = DirY[d];
                    int nx = node.x + dx;
                    int ny = node.y + dy;
                    if (nx < 0 || ny < 0 || nx >= width || ny >= height) continue;
                    int nidx = ny * width + nx;
                    if (blocked[nidx] != 0) continue;
                    if (dx != 0 && dy != 0)
                    {
                        if (blocked[node.y * width + nx] != 0) continue;
                        if (blocked[ny * width + node.x] != 0) continue;
                    }
                    int tentative = (int)Math.Min((long)int.MaxValue, (long)node.g + DirCost[d]);
                    if (tentative < gScores[nidx])
                    {
                        gScores[nidx] = tentative;
                        cameFrom[nidx] = idx;
                        int h = Heuristic(goalX - nx, goalY - ny);
                        heap.Push(new OpenNode { f = tentative + h, h = h, x = nx, y = ny, g = tentative });
                    }
                }
            }
            return NativeAbi.ErrNoPath;
        }
    }
}
