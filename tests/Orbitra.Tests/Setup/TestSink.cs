using System.Collections.Concurrent;

namespace Orbitra.Tests.Setup;

internal sealed class TestSink
{
    public ConcurrentQueue<string> PipelineHits { get; } = [];
    public ConcurrentQueue<string> DispatchCallHits { get; } = [];
}
