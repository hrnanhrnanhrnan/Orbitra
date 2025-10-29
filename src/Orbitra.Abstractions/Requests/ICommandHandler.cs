namespace Orbitra.Abstractions.Requests;

/// <summary>
/// Handles a specific <see cref="ICommand{TResult}"/> type.
/// </summary>
/// <typeparam name="TCommand">The concrete command type.</typeparam>
/// <typeparam name="TResult">The result type produced by the command.</typeparam>
public interface ICommandHandler<in TCommand, TResult> : IRequestHandler<TCommand, TResult>
    where TCommand : ICommand<TResult>;
