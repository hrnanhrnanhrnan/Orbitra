namespace Orbitra.Core.Pipelines.Abstractions;

/// <summary>
/// Minimal abstraction implemented by each container adapter to bind open generic pipeline behaviours.
/// </summary>
public interface IServiceRegistrator
{
    /// <summary>
    /// Registers an open generic service mapping for the pipeline behaviour family.
    /// For open generic <paramref name="implementation"/> types the generic type definition is used when deduplicating.
    /// </summary>
    /// <param name="serviceOpenGeneric">e.g. <c>typeof(Orbitra.Abstractions.Pipelines.IPipelineBehaviour&lt;,&gt;)</c></param>
    /// <param name="implementation">Open or closed type (e.g. <c>LoggingBehaviour&lt;,&gt;</c>).</param>
    /// <param name="lifetime">Container-agnostic lifetime.</param>
    void AddOpenGeneric(Type serviceOpenGeneric, Type implementation, TypeLifetime lifetime);
}
