namespace Orbitra.Abstractions.Requests;

/// <summary>
/// Marker interface for a command request that produces a result.
/// Commands represent intent to change application state.
/// </summary>
/// <typeparam name="TResult">The result type produced by the command.</typeparam>
public interface ICommand<TResult> : IRequest<TResult>;
