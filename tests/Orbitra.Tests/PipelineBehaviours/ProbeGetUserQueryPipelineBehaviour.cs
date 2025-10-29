using Orbitra.Abstractions.Pipelines;
using Orbitra.Tests.Setup;
using Orbitra.Tests.Requests;
using Orbitra.Abstractions.Requests;

namespace Orbitra.Tests.PipelineBehaviours;

internal sealed class ProbeGetUserQueryPipelineBehaviour<TReq, TRes>(TestSink sink)
    : IPipelineBehaviour<TReq, TRes>
        where TReq : IRequest<TRes>
{
    public Task<TRes> HandleAsync(TReq request, DispatchHandlerDelegate<TRes> next, CancellationToken token = default)
    {
        if (request is GetUserQuery query)
        {
            sink.PipelineHits.Enqueue($"GetUserQuery:{query.Id}");
        }

        return next();
    }
}
