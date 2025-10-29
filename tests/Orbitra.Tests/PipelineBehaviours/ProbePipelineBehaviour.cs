using Orbitra.Abstractions.Pipelines;
using Orbitra.Abstractions.Requests;
using Orbitra.Tests.Setup;

namespace Orbitra.Tests.PipelineBehaviours;

internal class ProbePipelineBehaviour<TReq, TRes>(TestSink sink, string name)
    : IPipelineBehaviour<TReq, TRes>
        where TReq : IRequest<TRes>
{
    private readonly string _name = name;
    private readonly TestSink _sink = sink;

    public ProbePipelineBehaviour(TestSink sink) : this(sink, "Probe") { }

    public Task<TRes> HandleAsync(TReq input, DispatchHandlerDelegate<TRes> next, CancellationToken token = default)
    {
        _sink.PipelineHits.Enqueue($"{_name}:{typeof(TReq).Name}");
        return next();
    }
}
