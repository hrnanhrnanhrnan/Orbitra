using System.Threading;
using System.Threading.Tasks;
using Orbitra.Abstractions.Requests;

namespace Orbitra.Abstractions.Dispatching;

/// <summary>
/// Entry point for sending requests through the Orbitra pipeline.
/// </summary>
public interface IDispatcher
{
    /// <summary>
    /// Sends a request through the configured pipeline and returns the handler result.
    /// </summary>
    /// <typeparam name="TResult">The response type produced by the matching request handler.</typeparam>
    /// <param name="request">
    /// The request to dispatch. Must implement <see cref="IRequest{TResult}"/>.
    /// The dispatcher locates a single matching handler (request → response) and executes
    /// it through any registered pipeline behaviours in order.
    /// </param>
    /// <param name="token">
    /// A cancellation token that cooperatively cancels pipeline behaviours and the handler.
    /// If cancellation is signaled before completion, the returned task is canceled.
    /// </param>
    /// <returns>
    /// A task that completes with the handler’s <typeparamref name="TResult"/> or faults if
    /// the pipeline/handler throws. Exceptions are not swallowed or wrapped.
    /// </returns>
    /// <remarks>
    /// Behaviours execute in registration order and may short-circuit, transform the request/response,
    /// or handle exceptions. Exactly one handler should exist for each request type; ambiguity results in an error.
    /// </remarks>
    Task<TResult> DispatchAsync<TResult>(IRequest<TResult> request, CancellationToken token = default);
}
