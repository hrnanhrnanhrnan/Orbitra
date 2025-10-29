namespace Orbitra.Abstractions.Requests;

/// <summary>
/// Handles a specific <see cref="IQuery{TResult}"/> type.
/// </summary>
/// <typeparam name="TQuery">The concrete query type.</typeparam>
/// <typeparam name="TResult">The result type produced by the query.</typeparam>
public interface IQueryHandler<in TQuery, TResult> : IRequestHandler<TQuery, TResult>
    where TQuery : IQuery<TResult>;
