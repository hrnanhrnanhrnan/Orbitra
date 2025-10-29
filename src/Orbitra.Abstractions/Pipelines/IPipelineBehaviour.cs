using System.Threading;
using System.Threading.Tasks;
using Orbitra.Abstractions.Requests;

namespace Orbitra.Abstractions.Pipelines;

/// <summary>
/// Defines a pipeline behaviour that can observe, modify, or short-circuit the handling of a request.
/// Behaviours run in registration order and should call <c>next</c> to continue the pipeline.
/// </summary>
/// <typeparam name="TRequest">The request type.</typeparam>
/// <typeparam name="TResult">The result type produced by the request.</typeparam>
public interface IPipelineBehaviour<TRequest, TResult>
    where TRequest : IRequest<TResult>
{
    /// <summary>
    /// Handles <paramref name="request"/> either by returning a result directly or by invoking <paramref name="next"/>.
    /// Implementations should be side-effect free where possible and honor <paramref name="token"/>.
    /// </summary>
    /// <param name="request">The request instance.</param>
    /// <param name="next">Continuation delegate to invoke the next behaviour or the final handler.</param>
    /// <param name="token">Cancellation token.</param>
    /// <returns>The eventual result for the request.</returns>
    Task<TResult> HandleAsync(TRequest request, DispatchHandlerDelegate<TResult> next, CancellationToken token = default);
}
