using System.Threading.Tasks;

namespace Orbitra.Abstractions.Pipelines;

/// <summary>
/// Represents the continuation (the next component) in the request handling pipeline.
/// Pipeline behaviours invoke this delegate to pass control to the next behaviour or the final handler.
/// </summary>
/// <typeparam name="TResult">The response type produced by the pipeline/handler.</typeparam>
public delegate Task<TResult> DispatchHandlerDelegate<TResult>();
