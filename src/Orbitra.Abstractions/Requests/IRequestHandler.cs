using System.Threading;
using System.Threading.Tasks;

namespace Orbitra.Abstractions.Requests;

/// <summary>
/// Handles a specific <see cref="IRequest{TResult}"/> type and returns its result.
/// </summary>
/// <typeparam name="TRequest">The concrete request type.</typeparam>
/// <typeparam name="TResult">The result type produced by the request.</typeparam>
public interface IRequestHandler<in TRequest, TResult> where TRequest : IRequest<TResult>
{
    /// <summary>
    /// Processes the given <paramref name="request"/> and returns the resulting value.
    /// Implementations should honor <paramref name="token"/> for cooperative cancellation.
    /// </summary>
    /// <param name="request">The request instance.</param>
    /// <param name="token">Cancellation token.</param>
    Task<TResult> HandleAsync(TRequest request, CancellationToken token = default);
}
