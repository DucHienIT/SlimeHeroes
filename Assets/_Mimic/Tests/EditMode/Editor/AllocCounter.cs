using System;
using Unity.Profiling;

namespace Mimic.Tests
{
    // Managed bytes allocated so far this editor frame. Unity's Mono has no working
    // GC.GetAllocatedBytesForCurrentThread (it returns 0); this profiler counter is exact and needs no Profiler
    // window. It counts every thread, so a test keeps the quietest of a few identical runs.
    public sealed class AllocCounter : IDisposable
    {
        private ProfilerRecorder _recorder = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Allocated In Frame");

        public long Now => _recorder.CurrentValue;

        public void Dispose() => _recorder.Dispose();
    }
}
