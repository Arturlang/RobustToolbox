using System;
using System.Collections.Generic;

namespace Robust.Client.Graphics.Clyde
{
    // Counters of why draw batches end (IClyde.GetBatchBreaks), for content that wants to batch better
    internal sealed partial class Clyde
    {
        private readonly long[] _batchBreaks = new long[(int) BatchBreakReason.Count];
        private bool _batchBreakStats, _batchBreakDetail;

        public bool BatchBreakStats
        {
            get => _batchBreakStats;
            set => _batchBreakStats = value;
        }

        public bool BatchBreakDetail
        {
            get => _batchBreakDetail;
            set => _batchBreakDetail = value;
        }

        public void GetBatchBreaks(long[] into)
        {
            Array.Copy(_batchBreaks, into, Math.Min(into.Length, _batchBreaks.Length));
        }

        private void CountBatchBreak(BatchBreakReason reason)
        {
            _batchBreaks[(int) reason]++;
        }

        private BatchBreakReason StateBreakReason(in BatchMetaData old, ClydeHandle textureId, bool indexed,
            BatchPrimitiveType primitiveType, ClydeHandle shaderInstance)
        {
            var texture = old.TextureId != textureId;
            var shader = old.ShaderInstance != shaderInstance;
            if (texture && shader)
                return BatchBreakReason.TextureAndShader;

            if (texture)
            {
                return IsTargetTexture(old.TextureId) || IsTargetTexture(textureId)
                    ? BatchBreakReason.TextureTarget
                    : BatchBreakReason.TextureImage;
            }

            if (shader)
            {
                if (!_shaderInstances.TryGetValue(old.ShaderInstance, out var a) ||
                    !_shaderInstances.TryGetValue(shaderInstance, out var b) ||
                    a.ShaderHandle != b.ShaderHandle)
                    return BatchBreakReason.ShaderProgram;

                return _batchBreakDetail && SameShaderState(a, b)
                    ? BatchBreakReason.ShaderParamsEqual
                    : BatchBreakReason.ShaderParams;
            }

            return BatchBreakReason.Primitive;
        }

        private bool IsTargetTexture(ClydeHandle id)
        {
            return _loadedTextures.TryGetValue(id, out var t) && t.TexturePixelType == TexturePixelType.RenderTarget;
        }

        private static bool SameShaderState(LoadedShaderInstance a, LoadedShaderInstance b)
        {
            if (!a.Stencil.Equals(b.Stencil) || a.Parameters.Count != b.Parameters.Count)
                return false;

            foreach (var (name, value) in a.Parameters)
            {
                if (!b.Parameters.TryGetValue(name, out var other) || !ParameterEquals(value, other))
                    return false;
            }

            return true;
        }

        private static bool ParameterEquals(object a, object b)
        {
            if (a is Array arrA && b is Array arrB)
            {
                if (arrA.Length != arrB.Length)
                    return false;
                for (var i = 0; i < arrA.Length; i++)
                {
                    if (!Equals(arrA.GetValue(i), arrB.GetValue(i)))
                        return false;
                }

                return true;
            }

            return Equals(a, b);
        }
    }
}
