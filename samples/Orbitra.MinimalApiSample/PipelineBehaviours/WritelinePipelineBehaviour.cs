using Orbitra.Abstractions.Pipelines;
using Orbitra.Abstractions.Requests;

namespace Orbitra.MinimalApiSample.PipelineBehaviours;

internal sealed class WritelinePipelineBehaviour<TRequest, TResult>
    : IPipelineBehaviour<TRequest, TResult>
        where TRequest : IRequest<TResult>
{
    public Task<TResult> HandleAsync(TRequest request, DispatchHandlerDelegate<TResult> next, CancellationToken token = default)
    {
        Console.WriteLine($"{request?.GetType()?.Name ?? "Unknown request"} incoming");
        return next();
    }
}
