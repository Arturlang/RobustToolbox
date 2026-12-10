namespace Robust.Client.Graphics
{
    /// <summary>
    /// Render counters for an on-screen performance display. Totals count from the start; take the difference of
    /// two reads for a rate. "Last" values are of the last rendered frame.
    /// </summary>
    public struct ClydeFrameStats
    {
        /// <summary>Frames rendered (Clyde.Render calls that drew)</summary>
        public long Frames;

        /// <summary>
        /// Stopwatch ticks in the UI draw (with the controls' own viewports) and in the buffer swap; counted only
        /// while <see cref="Robust.Shared.Timing.LoopStats.On"/>
        /// </summary>
        public long UiTicks, SwapTicks;

        public int LastGLDrawCalls, LastClydeDrawCalls, LastBatches;

        /// <summary>The same counted over all frames before the last (since start)</summary>
        public long TotalGLDrawCalls, TotalClydeDrawCalls, TotalBatches;

        /// <summary>GL state calls made for draw batches (texture binds, batch uniforms, blend), since start</summary>
        public long TotalBatchStateCalls;

        /// <summary>Stopwatch ticks spent in batch upload and GL submission, since start, while LoopStats.On</summary>
        public long SubmitTicks;

        /// <summary>Render targets made since the start, and alive now</summary>
        public long RenderTargetsMade;
        public int RenderTargetsAlive;

        /// <summary>Textures alive now and their size estimate (bytes; render target colour textures included)</summary>
        public int Textures;
        public long TextureBytes;

        /// <summary>
        /// GPU frame time (<see cref="IClyde.GpuFrameTiming"/> on): frames timed, their total ms, the longest since
        /// the last read that asked for a reset. Available false: the driver has no timer queries.
        /// </summary>
        public long GpuFrames;
        public double GpuMsTotal, GpuMsMax;
        public bool GpuTimingAvailable;

        /// <summary>The GPU's name and the OpenGL version string</summary>
        public string? Renderer, GLVersion;
    }
}
