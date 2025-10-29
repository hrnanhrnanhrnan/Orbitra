namespace Orbitra.Core.Pipelines.Abstractions;

/// <summary>
/// Root configurator for wiring pipeline behaviours into both the DI container and the dispatcher.
/// <para>
/// Typical flow:
/// <list type="number">
///   <item><description><see cref="IPipelineBehaviourStart.AddPipelineBehaviour(Type, TypeLifetime)"/> to begin a new registration.</description></item>
///   <item><description>Optionally call <see cref="IPipelineBehaviourRules.EnabledWhen(Func{Type, bool})"/> (or async overloads) to gate the whole registration.</description></item>
///   <item><description>Refine selection via <c>Include*</c>/<c>Exclude*</c> and add request gates via <c>When</c>/<c>Unless</c>.</description></item>
///   <item><description>Optionally call <c>.OtherwiseAll()</c> (extension) immediately after a gate to define a fallback branch.</description></item>
/// </list>
/// </para>
/// <remarks>
/// Container binding for a behaviour family is registered once (deduplicated):
/// for open generics the generic type definition is used as the key.
/// Behaviour <i>registrations</i> can still be added multiple times for branching without creating duplicate DI bindings.
/// Execution order of registrations is preserved.
/// </remarks>
/// </summary>
public interface IDispatcherConfigurator : IPipelineBehaviourStart
{
    /// <summary>
    /// Minimal container-agnostic facade for adding arbitrary services used by behaviours.
    /// </summary>
    IServiceRegistratorFacade Services { get; }
}
