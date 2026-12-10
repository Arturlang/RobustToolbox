using System;
using OpenToolkit.Graphics.OpenGL4;
using Robust.Shared.Timing;

namespace Robust.Client.Graphics.Clyde
{
    // Counters for IClyde.GetFrameStats (an on-screen performance display). GPU frame time: one timestamp query at
    // the frame's start and one at its end, read some frames later so the CPU does not wait for the GPU.
    internal sealed partial class Clyde
    {
        private const int GpuTimerLag = 4;

        private long _fsFrames, _fsUiTicks, _fsSwapTicks, _fsTextureBytes;
        private bool _gpuTimerOn, _gpuTimerBroken, _gpuTimerInFrame;
        private readonly int[] _gpuTimerQueries = new int[(GpuTimerLag + 1) * 2];
        private readonly bool[] _gpuTimerUsed = new bool[GpuTimerLag + 1];
        private int _gpuTimerPos;
        private long _gpuTimerFrames;
        private double _gpuTimerMsTotal, _gpuTimerMsMax;

        public bool GpuFrameTiming
        {
            get => _gpuTimerOn;
            set => _gpuTimerOn = value;
        }

        private bool GpuTimerAvailable => !_isGLES && !_gpuTimerBroken;

        public ClydeFrameStats GetFrameStats(bool resetPeaks)
        {
            var info = DebugInfo as ClydeDebugInfo;
            var stats = new ClydeFrameStats
            {
                Frames = _fsFrames,
                UiTicks = _fsUiTicks,
                SwapTicks = _fsSwapTicks,
                LastGLDrawCalls = _debugStats.LastGLDrawCalls,
                LastClydeDrawCalls = _debugStats.LastClydeDrawCalls,
                LastBatches = _debugStats.LastBatches,
                TotalGLDrawCalls = _debugStats.TotalGLDrawCalls,
                TotalClydeDrawCalls = _debugStats.TotalClydeDrawCalls,
                TotalBatches = _debugStats.TotalBatches,
                TotalBatchStateCalls = SubmitStateCalls,
                SubmitTicks = SubmitTicks,
                RenderTargetsMade = GpuStatsRtNew,
                RenderTargetsAlive = _renderTargets.Count,
                Textures = _loadedTextures.Count,
                TextureBytes = _fsTextureBytes,
                GpuFrames = _gpuTimerFrames,
                GpuMsTotal = _gpuTimerMsTotal,
                GpuMsMax = _gpuTimerMsMax,
                GpuTimingAvailable = GpuTimerAvailable,
                Renderer = info?.Renderer,
                GLVersion = info?.VersionString
            };

            if (resetPeaks)
                _gpuTimerMsMax = 0;
            return stats;
        }

        private static long TextureBytesOf(LoadedTexture texture)
        {
            return texture.MemoryPressure > 0 ? texture.MemoryPressure : (long) texture.Width * texture.Height * 4;
        }

        private void FrameStatsTextureAdded(LoadedTexture texture)
        {
            _fsTextureBytes += TextureBytesOf(texture);
        }

        private void FrameStatsTextureRemoved(LoadedTexture texture)
        {
            _fsTextureBytes -= TextureBytesOf(texture);
        }

        private void GpuTimerFrameBegin()
        {
            _gpuTimerInFrame = false;
            if (!_gpuTimerOn || !GpuTimerAvailable)
                return;

            try
            {
                _gpuTimerPos = (_gpuTimerPos + 1) % _gpuTimerUsed.Length;
                var slot = _gpuTimerPos * 2;
                if (_gpuTimerQueries[slot] == 0)
                {
                    _gpuTimerQueries[slot] = GL.GenQuery();
                    _gpuTimerQueries[slot + 1] = GL.GenQuery();
                }
                else if (_gpuTimerUsed[_gpuTimerPos])
                {
                    GpuTimerResolve(slot);
                }

                GL.QueryCounter(_gpuTimerQueries[slot], QueryCounterTarget.Timestamp);
                _gpuTimerUsed[_gpuTimerPos] = false;
                _gpuTimerInFrame = true;
            }
            catch (Exception e)
            {
                _gpuTimerBroken = true;
                _clydeSawmill.Warning($"GPU frame timing off: {e.Message}");
            }
        }

        private void GpuTimerFrameEnd()
        {
            if (!_gpuTimerInFrame)
                return;

            _gpuTimerInFrame = false;
            GL.QueryCounter(_gpuTimerQueries[_gpuTimerPos * 2 + 1], QueryCounterTarget.Timestamp);
            _gpuTimerUsed[_gpuTimerPos] = true;
        }

        // A result that is not there yet (a GPU more frames behind) is dropped, never waited for
        private void GpuTimerResolve(int slot)
        {
            GL.GetQueryObject(_gpuTimerQueries[slot + 1], GetQueryObjectParam.QueryResultAvailable, out int available);
            if (available == 0)
                return;

            GL.GetQueryObject(_gpuTimerQueries[slot], GetQueryObjectParam.QueryResult, out long start);
            GL.GetQueryObject(_gpuTimerQueries[slot + 1], GetQueryObjectParam.QueryResult, out long end);
            var ms = (end - start) / 1e6;
            _gpuTimerFrames++;
            _gpuTimerMsTotal += ms;
            _gpuTimerMsMax = Math.Max(_gpuTimerMsMax, ms);
        }

        // UI and swap times only while the loop's times are taken (LoopStats.On): no cost otherwise
        private static long FrameStatsNow() => LoopStats.On ? System.Diagnostics.Stopwatch.GetTimestamp() : 0;
    }
}
