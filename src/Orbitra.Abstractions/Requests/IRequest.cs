namespace Orbitra.Abstractions.Requests;

/// <summary>
/// Covariant marker interface for a request that produces a result.
/// </summary>
/// <typeparam name="TResult">The result type produced by the request.</typeparam>
public interface IRequest<out TResult>;
