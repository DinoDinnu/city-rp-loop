using System;
using System.Runtime.InteropServices;

namespace MobileRP.Native
{
    /// <summary>
    /// Stable ABI constants shared with native/src/lib.rs. Bump AbiVersion when
    /// any struct layout or function contract changes.
    /// </summary>
    public static class NativeAbi
    {
        public const string LibraryName = "mobilerp_native";
        public const int AbiVersion = 1;
        public const int ActionCount = 13;
        public const int ScheduleEntryCount = 6;

        public const int JobUnemployed = 0;
        public const int JobTaxiDriver = 1;

        public const int MoodHappy = 0;
        public const int MoodNeutral = 1;
        public const int MoodAnnoyed = 2;
        public const int MoodAngry = 3;
        public const int MoodScared = 4;
        public const int MoodSad = 5;
        public const int MoodExcited = 6;

        public const int ActivitySleep = 0;
        public const int ActivityEat = 1;
        public const int ActivityWork = 2;
        public const int ActivityShop = 3;
        public const int ActivitySocial = 4;

        public const int ErrNull = -1;
        public const int ErrRange = -2;
        public const int ErrBuffer = -3;
        public const int ErrNoPath = -4;
        public const int ErrPanic = -100;
    }

    /// <summary>Layout matches Rust NpcScoreInput (40 bytes, alignment 4).</summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct NpcScoreInput
    {
        public float hunger;
        public float energy;
        public float social;
        public float extraversion;
        public float honesty;
        public float bravery;
        public float curiosity;
        public float hour;
        public int mood;
        public int job;
    }

    /// <summary>Layout matches Rust ScheduleInput (24 bytes).</summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct ScheduleInput
    {
        public float hour;
        public float homeX;
        public float homeZ;
        public float workX;
        public float workZ;
        public int job;
    }

    /// <summary>Layout matches Rust ScheduleOutput (20 bytes).</summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct ScheduleOutput
    {
        public int index;
        public int activity;
        public float targetX;
        public float targetZ;
        public int entryCount;
    }

    public static class NpcScoreLayout
    {
        public static int SizeOfInput => Marshal.SizeOf(typeof(NpcScoreInput));
        public static int SizeOfScheduleInput => Marshal.SizeOf(typeof(ScheduleInput));
        public static int SizeOfScheduleOutput => Marshal.SizeOf(typeof(ScheduleOutput));
    }
}
