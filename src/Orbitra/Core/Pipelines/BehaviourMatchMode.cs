namespace Orbitra.Core.Pipelines;

/// <summary>
/// Describes which matching path the dispatcher will use for a behaviour registration
/// once rules have been compiled.
/// </summary>
/// <remarks>
/// This is set by the compiler based on the configured rules:
/// <list type="bullet">
///   <item><description><see cref="Always"/>: no narrowing rules require evaluation; behaviour applies unconditionally (subject to global <c>EnabledWhen*</c>).</description></item>
///   <item><description><see cref="TypeOnly"/>: matching depends solely on request <see cref="Type"/> (type-only selection/gates).</description></item>
///   <item><description><see cref="Advanced"/>: matching may inspect the request instance and/or <see cref="IServiceProvider"/> (instance-aware and/or async gates).</description></item>
/// </list>
/// </remarks>
public enum BehaviourMatchMode
{
    /// <summary>Behaviour applies without additional checks (aside from global enablement).</summary>
    Always,

    /// <summary>Only type-based selection/gates are required for matching.</summary>
    TypeOnly,

    /// <summary>Instance-aware and/or async rules are involved in matching.</summary>
    Advanced
}
