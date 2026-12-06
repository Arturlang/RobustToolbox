using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;
using OpenToolkit.Graphics.OpenGL4;
using Robust.Shared;
using Robust.Shared.Log;

namespace Robust.Client.Graphics.Clyde
{
    // Debug counters of the GPU work of a frame (cvar display.gpu_stats = frames per log line, 0 = off).
    // GPU time comes from GL timestamp queries at each render target change, read some frames later.
    // Each interval goes to the render target that was bound in it (its name, or the content's section tag).
    internal sealed partial class Clyde
    {
        private const int GpuStatsLag = 4;

        private sealed class GpuStatsFrame
        {
            public readonly List<int> Queries = new();
            public readonly List<int> Owners = new();
            public int SamplesQuery;
            public bool Used;
        }

        private int _gpuStatsEvery;
        private bool _gpuStatsBroken;
        private bool _gpuStatsInFrame;
        private readonly GpuStatsFrame[] _gpuStatsRing = new GpuStatsFrame[GpuStatsLag + 1];
        private int _gpuStatsRingPos;
        private readonly Stack<int> _gpuQueryPool = new();
        private readonly List<string> _gpuOwnerNames = new();
        private readonly Dictionary<string, int> _gpuOwnerIds = new();
        private readonly List<int> _gpuOwnerStack = new();
        private readonly Stopwatch _gpuStatsCpu = new();
        private ISawmill? _gpuStatsSawmill;
        private string? _gpuTag;

        // Totals of the report window
        private int _gsFrames, _gsResolved, _gsDropped;
        private double _gsCpuMs, _gsGpuMs, _gsGpuMaxMs;
        private long _gsSamples, _gsClearPx, _gsRtBinds, _gsGlDraws, _gsBatches, _gsRtNew, _gsRtNewPx, _gsUploadBytes;
        private long _gsWindowPx;
        private double[] _gsOwnerNs = new double[64];
        private long[] _gsOwnerCount = new long[64];

        // Per frame counters, written by the render code
        private long _gsFrameClearPx, _gsFrameRtBinds;
        internal long GpuStatsUploadBytes;
        internal long GpuStatsRtNew, GpuStatsRtNewPx;

        private void GpuStatsInit()
        {
            _cfg.OnValueChanged(CVars.DisplayGpuStats, v => _gpuStatsEvery = Math.Max(0, v), true);
            for (var i = 0; i < _gpuStatsRing.Length; i++)
                _gpuStatsRing[i] = new GpuStatsFrame();
        }

        private bool GpuStatsOn => _gpuStatsEvery > 0 && !_gpuStatsBroken;

        private int GpuOwnerId(string name)
        {
            if (_gpuOwnerIds.TryGetValue(name, out var id))
                return id;

            id = _gpuOwnerNames.Count;
            _gpuOwnerNames.Add(name);
            _gpuOwnerIds.Add(name, id);
            if (id >= _gsOwnerNs.Length)
            {
                Array.Resize(ref _gsOwnerNs, _gsOwnerNs.Length * 2);
                Array.Resize(ref _gsOwnerCount, _gsOwnerCount.Length * 2);
            }

            return id;
        }

        private int GpuQuery()
        {
            return _gpuQueryPool.Count > 0 ? _gpuQueryPool.Pop() : GL.GenQuery();
        }

        private void GpuMark(int owner)
        {
            var frame = _gpuStatsRing[_gpuStatsRingPos];
            var q = GpuQuery();
            GL.QueryCounter(q, QueryCounterTarget.Timestamp);
            frame.Queries.Add(q);
            frame.Owners.Add(owner);
        }

        private void GpuStatsFrameBegin()
        {
            _gpuStatsInFrame = false;
            if (!GpuStatsOn)
                return;

            try
            {
                _gpuStatsRingPos = (_gpuStatsRingPos + 1) % _gpuStatsRing.Length;
                var frame = _gpuStatsRing[_gpuStatsRingPos];
                if (frame.Used)
                    GpuStatsResolve(frame);

                frame.Used = true;
                _gpuOwnerStack.Clear();
                _gpuOwnerStack.Add(GpuOwnerId("window"));
                _gpuTag = null;
                _gsFrameClearPx = 0;
                _gsFrameRtBinds = 0;
                frame.SamplesQuery = GpuQuery();
                GL.BeginQuery(QueryTarget.SamplesPassed, frame.SamplesQuery);
                GpuMark(_gpuOwnerStack[^1]);
                _gpuStatsCpu.Restart();
                _gpuStatsInFrame = true;
                if (GL.GetError() != ErrorCode.NoError)
                    throw new InvalidOperationException("GL error");
            }
            catch (Exception e)
            {
                _gpuStatsBroken = true;
                _gpuStatsInFrame = false;
                _clydeSawmill.Warning($"GPU stats off: {e.Message}");
            }
        }

        private void GpuStatsFrameEnd()
        {
            if (!_gpuStatsInFrame)
                return;

            _gpuStatsInFrame = false;
            var frame = _gpuStatsRing[_gpuStatsRingPos];
            GpuMark(-1);
            GL.EndQuery(QueryTarget.SamplesPassed);
            _gsCpuMs += _gpuStatsCpu.Elapsed.TotalMilliseconds;
            _gsFrames++;
            _gsClearPx += _gsFrameClearPx;
            _gsRtBinds += _gsFrameRtBinds;
            _gsGlDraws += _debugStats.LastGLDrawCalls;
            _gsBatches += _debugStats.LastBatches;
            _gsWindowPx = (long) ScreenSize.X * ScreenSize.Y;

            if (_gsFrames >= _gpuStatsEvery)
                GpuStatsReport();
        }

        // Content code may mark a part of its drawing, to see its GPU time apart
        public void GpuSection(string? tag)
        {
            if (!_gpuStatsInFrame || _gpuOwnerStack.Count == 0)
                return;

            FlushRenderQueue();
            _gpuTag = tag;
            var baseName = _gpuOwnerNames[_gpuOwnerStack[^1]];
            var bar = baseName.IndexOf('|');
            if (bar >= 0)
                baseName = baseName[..bar];
            var owner = GpuOwnerId(tag == null ? baseName : baseName + "|" + tag);
            _gpuOwnerStack[^1] = owner;
            GpuMark(owner);
        }

        private void GpuStatsEnterTarget(LoadedRenderTarget rt, bool clear)
        {
            if (!_gpuStatsInFrame)
                return;

            _gsFrameRtBinds++;
            if (clear)
                _gsFrameClearPx += (long) rt.Size.X * rt.Size.Y;
            // An unnamed target (a pooled one) goes under the section tag that is set
            var owner = GpuOwnerId(rt.Name ?? (_gpuTag != null ? "@" + _gpuTag : $"rt {rt.Size.X}x{rt.Size.Y}"));
            _gpuOwnerStack.Add(owner);
            GpuMark(owner);
        }

        private void GpuStatsExitTarget()
        {
            if (!_gpuStatsInFrame || _gpuOwnerStack.Count < 2)
                return;

            _gpuOwnerStack.RemoveAt(_gpuOwnerStack.Count - 1);
            GpuMark(_gpuOwnerStack[^1]);
        }

        private void GpuStatsResolve(GpuStatsFrame frame)
        {
            frame.Used = false;
            var queries = frame.Queries;
            var ok = queries.Count >= 2;
            if (ok)
            {
                GL.GetQueryObject(queries[^1], GetQueryObjectParam.QueryResultAvailable, out int available);
                ok = available != 0;
            }

            if (ok)
            {
                long prev = 0;
                long first = 0;
                for (var i = 0; i < queries.Count; i++)
                {
                    GL.GetQueryObject(queries[i], GetQueryObjectParam.QueryResult, out long ts);
                    if (i == 0)
                        first = ts;
                    else
                    {
                        var owner = frame.Owners[i - 1];
                        _gsOwnerNs[owner] += ts - prev;
                        _gsOwnerCount[owner]++;
                    }

                    prev = ts;
                }

                var ms = (prev - first) / 1e6;
                _gsGpuMs += ms;
                _gsGpuMaxMs = Math.Max(_gsGpuMaxMs, ms);
                GL.GetQueryObject(frame.SamplesQuery, GetQueryObjectParam.QueryResult, out long samples);
                _gsSamples += samples;
                _gsResolved++;
            }
            else
            {
                _gsDropped++;
            }

            foreach (var q in queries)
                _gpuQueryPool.Push(q);
            _gpuQueryPool.Push(frame.SamplesQuery);
            queries.Clear();
            frame.Owners.Clear();
        }

        private void GpuStatsReport()
        {
            _gpuStatsSawmill ??= _logManager.GetSawmill("gpustats");
            var n = Math.Max(_gsFrames, 1);
            var r = Math.Max(_gsResolved, 1);
            var win = Math.Max(_gsWindowPx, 1);
            var sb = new StringBuilder();
            sb.Append($"GPUSTATS frames={_gsFrames} resolved={_gsResolved} dropped={_gsDropped} ");
            sb.Append($"window={ScreenSize.X}x{ScreenSize.Y} cpu_ms={_gsCpuMs / n:F2} gpu_ms={_gsGpuMs / r:F2} gpu_max_ms={_gsGpuMaxMs:F2} ");
            sb.Append($"frag_mpx={_gsSamples / (double) r / 1e6:F2} overdraw={_gsSamples / (double) r / win:F1} ");
            sb.Append($"clear_mpx={_gsClearPx / (double) n / 1e6:F2} rt_binds={_gsRtBinds / (double) n:F1} ");
            sb.Append($"gl_draws={_gsGlDraws / (double) n:F0} batches={_gsBatches / (double) n:F0} ");
            sb.Append($"rt_new={GpuStatsRtNew - _gsRtNew} rt_new_mpx={(GpuStatsRtNewPx - _gsRtNewPx) / 1e6:F2} ");
            sb.Append($"upload_kb={(GpuStatsUploadBytes - _gsUploadBytes) / 1024.0 / n:F1}/frame top=");
            var order = Enumerable.Range(0, _gpuOwnerNames.Count)
                .Where(i => _gsOwnerNs[i] > 0)
                .OrderByDescending(i => _gsOwnerNs[i])
                .Take(14);
            foreach (var i in order)
                sb.Append($"{_gpuOwnerNames[i].Replace(' ', '_')}:{_gsOwnerNs[i] / r / 1e6:F3}ms/{_gsOwnerCount[i] / (double) r:F1};");

            _gpuStatsSawmill.Info(sb.ToString());

            _gsFrames = _gsResolved = _gsDropped = 0;
            _gsCpuMs = _gsGpuMs = _gsGpuMaxMs = 0;
            _gsSamples = _gsClearPx = _gsRtBinds = _gsGlDraws = _gsBatches = 0;
            _gsRtNew = GpuStatsRtNew;
            _gsRtNewPx = GpuStatsRtNewPx;
            _gsUploadBytes = GpuStatsUploadBytes;
            Array.Clear(_gsOwnerNs);
            Array.Clear(_gsOwnerCount);
        }
    }
}
