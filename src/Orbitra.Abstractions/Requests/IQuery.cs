namespace Orbitra.Abstractions.Requests;

/// <summary>
/// Marker interface for a query request that produces a result.
/// Queries represent data retrieval without side effects.
/// </summary>
/// <typeparam name="TResult">The result type produced by the query.</typeparam>
public interface IQuery<TResult> : IRequest<TResult>;
