namespace Robust.Client.Graphics.Clyde
{
    internal sealed partial class Clyde
    {
        private readonly ClydeDebugStats _debugStats = new();

        public string SystemDescription => DebugInfo is not ClydeDebugInfo info
            ? System.Runtime.InteropServices.RuntimeInformation.OSDescription
            : $"{info.Renderer}; {info.VersionString}; {info.WindowingApi}; " +
              System.Runtime.InteropServices.RuntimeInformation.OSDescription;

        private sealed record ClydeDebugInfo(
            OpenGLVersion OpenGLVersion,
            string Renderer,
            string Vendor,
            string VersionString,
            bool Overriding,
            string WindowingApi) : IClydeDebugInfo;

        private sealed class ClydeDebugStats : IClydeDebugStats
        {
            public int LastGLDrawCalls { get; set; }
            public int LastClydeDrawCalls { get; set; }
            public int LastBatches { get; set; }
            public (int vertices, int indices) LargestBatchSize => (LargestBatchVertices, LargestBatchIndices);
            public int LargestBatchVertices { get; set; }
            public int LargestBatchIndices { get; set; }
            public int TotalLights { get; set; }
            public int ShadowLights { get; set; }
            public int Occluders { get; set; }
            public int Entities { get; set; }

            // Since start, for rates
            public long TotalGLDrawCalls, TotalClydeDrawCalls, TotalBatches;

            public void Reset()
            {
                TotalGLDrawCalls += LastGLDrawCalls;
                TotalClydeDrawCalls += LastClydeDrawCalls;
                TotalBatches += LastBatches;
                LastGLDrawCalls = 0;
                LastClydeDrawCalls = 0;
                LastBatches = 0;
                LargestBatchVertices = 0;
                LargestBatchIndices = 0;
                TotalLights = 0;
                ShadowLights = 0;
                Occluders = 0;
                Entities = 0;
            }
        }
    }
}
