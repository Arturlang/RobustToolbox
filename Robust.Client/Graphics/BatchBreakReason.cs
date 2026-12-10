namespace Robust.Client.Graphics
{
    /// <summary>
    /// Why a draw batch ended (<see cref="IClyde.GetBatchBreaks"/>). Each batch ends once, so the counts add up to
    /// the batches made.
    /// </summary>
    public enum BatchBreakReason : byte
    {
        /// <summary>Next quad has another texture; both are loaded images</summary>
        TextureImage,
        /// <summary>Next quad has another texture; one of them is a render target's</summary>
        TextureTarget,
        /// <summary>Next quad has another shader program</summary>
        ShaderProgram,
        /// <summary>Next quad has another instance of the same program, with other parameters</summary>
        ShaderParams,
        /// <summary>Next quad has another instance of the same program with equal parameters (detail on only)</summary>
        ShaderParamsEqual,
        /// <summary>Texture and shader instance both change</summary>
        TextureAndShader,
        /// <summary>Primitive type or indexed changes</summary>
        Primitive,
        ProjView,
        Scissor,
        Clear,
        Viewport,
        RenderTarget,
        /// <summary>RenderInRenderTarget: the queue is flushed on entry and on exit</summary>
        RtEnter,
        RtExit,
        /// <summary>Other flushes of the queue (end of a pass, screen copy, other)</summary>
        Flush,
        /// <summary>The vertex or index buffer is full</summary>
        BufferFull,
        /// <summary>The next call is DrawPrimitives, which makes its own batch</summary>
        Primitives,
        /// <summary>A batch made by DrawPrimitives (one each call)</summary>
        OwnBatch,
        Count
    }
}
