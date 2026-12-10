using System;

namespace Robust.Shared.Timing
{
    /// <summary>
    /// Counters for an on-screen performance display: main loop time by part (while <see cref="On"/>), and memory
    /// numbers content cannot read in the sandbox. Totals count from when On was set; take the difference of two reads.
    /// </summary>
    public static class LoopStats
    {
        /// <summary>Off: the loop takes no times (no cost)</summary>
        public static bool On;

        /// <summary>Stopwatch ticks in each part of the main loop, and loop passes</summary>
        public static long InputTicks, TickTicks, UpdateTicks, RenderTicks, Passes;

        public static long Frequency => System.Diagnostics.Stopwatch.Frequency;

        /// <summary>Bytes on the managed heap (no collection)</summary>
        public static long ManagedHeapBytes => GC.GetTotalMemory(false);

        /// <summary>Bytes the main thread allocated since it started</summary>
        public static long ThreadAllocatedBytes => GC.GetAllocatedBytesForCurrentThread();

        public static int GcCount(int generation) => GC.CollectionCount(generation);

        /// <summary>All GC pauses since the process started</summary>
        public static TimeSpan GcPauseTotal => GC.GetTotalPauseDuration();

        /// <summary>The process's physical memory (working set / resident set)</summary>
        public static long ProcessBytes => Environment.WorkingSet;

        internal static long Now => On ? System.Diagnostics.Stopwatch.GetTimestamp() : 0;
    }
}
