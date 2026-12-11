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

        /// <summary>Drawn frames in the ring (while On); entry i is at i % FrameRing</summary>
        public const int FrameRing = 4096;
        public static long FramesInRing;

        /// <summary>Per drawn frame, Stopwatch ticks: render start, swap start, swap end (time stamps); map,
        /// GL finish, compositor wait in the swap (lengths)</summary>
        public static readonly long[] FrameRenderStart = new long[FrameRing], FrameSwapStart = new long[FrameRing],
            FrameSwapEnd = new long[FrameRing], FrameMap = new long[FrameRing], FrameFinish = new long[FrameRing],
            FrameFlush = new long[FrameRing], FrameCpu = new long[FrameRing];

        /// <summary>Content adds the map draw ticks of the frame being drawn</summary>
        public static long FrameMapTicks;

        /// <summary>The compositor wait (DwmFlush) of the last swap</summary>
        public static long SwapFlushTicks;

        /// <summary>The last swap's swap interval calls and the swap call itself</summary>
        public static long SwapSetIntervalTicks, SwapWindowTicks;

        /// <summary>Swap interval changes made in swaps (always counted)</summary>
        public static long SwapIntervalSets;
        public static readonly long[] FrameSetInterval = new long[FrameRing], FrameSwapWindow = new long[FrameRing];

        /// <summary>Test: GL finish before each frame's draw (the GPU queue drained; its wait in FrameFinish)</summary>
        public static bool FinishBeforeFrame;

        /// <summary>Test: the frame limiter spins this many Stopwatch ticks at the end of its sleep (long: spin all)</summary>
        public static long LimitSpinTicks;

        /// <summary>Test: before each frame's draw, a fixed ALU loop and a fixed walk over 256 KiB, timed
        /// (core clock and cache warmth; in FrameCalAlu / FrameCalMem)</summary>
        public static bool Calibrate;
        public static readonly long[] FrameCalAlu = new long[FrameRing], FrameCalMem = new long[FrameRing];
        private static int[]? _calChain;
        private static long _calAlu, _calMem;
        public static int CalSink;

        internal static void RunCalibrate()
        {
            if (!Calibrate)
            {
                _calAlu = _calMem = 0;
                return;
            }

            if (_calChain == null)
            {
                // A random cycle over 64 Ki ints (256 KiB)
                var n = 65536;
                var order = new int[n];
                for (var i = 0; i < n; i++)
                    order[i] = i;
                var rng = new System.Random(1);
                for (var i = n - 1; i > 0; i--)
                {
                    var j = rng.Next(i + 1);
                    (order[i], order[j]) = (order[j], order[i]);
                }

                _calChain = new int[n];
                for (var i = 0; i < n; i++)
                    _calChain[order[i]] = order[(i + 1) % n];
            }

            var t0 = System.Diagnostics.Stopwatch.GetTimestamp();
            uint x = 2463534242;
            for (var i = 0; i < 100_000; i++)
            {
                x ^= x << 13;
                x ^= x >> 17;
                x ^= x << 5;
            }

            var t1 = System.Diagnostics.Stopwatch.GetTimestamp();
            var p = 0;
            var chain = _calChain;
            for (var i = 0; i < 16384; i++)
                p = chain[p];

            var t2 = System.Diagnostics.Stopwatch.GetTimestamp();
            CalSink = (int)x + p;
            _calAlu = t1 - t0;
            _calMem = t2 - t1;
        }

        internal static void FrameDone(long renderStart, long swapStart, long swapEnd, long finish)
        {
            FrameCalAlu[(int)(FramesInRing % FrameRing)] = _calAlu;
            FrameCalMem[(int)(FramesInRing % FrameRing)] = _calMem;
            var i = (int)(FramesInRing % FrameRing);
            FrameRenderStart[i] = renderStart;
            FrameSwapStart[i] = swapStart;
            FrameSwapEnd[i] = swapEnd;
            FrameMap[i] = FrameMapTicks;
            FrameFinish[i] = finish;
            FrameFlush[i] = SwapFlushTicks;
            FrameSetInterval[i] = SwapSetIntervalTicks;
            FrameSwapWindow[i] = SwapWindowTicks;
            SwapSetIntervalTicks = SwapWindowTicks = 0;
            FrameCpu[i] = System.Threading.Thread.GetCurrentProcessorId();
            FrameMapTicks = 0;
            SwapFlushTicks = 0;
            FramesInRing++;
        }
    }
}
