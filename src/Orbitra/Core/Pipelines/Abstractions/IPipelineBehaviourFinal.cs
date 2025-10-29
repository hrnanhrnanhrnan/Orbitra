namespace Orbitra.Core.Pipelines.Abstractions;

/// <summary>
/// Final stage returned immediately after a gate (<c>When</c>/<c>Unless</c>).
/// <para>
/// From here you can either call the <c>.OtherwiseAll()</c> extension to define a fallback branch,
/// or start a new behaviour via <see cref="IPipelineBehaviourStart.AddPipelineBehaviour(Type, TypeLifetime)"/>.
/// You cannot modify selection or add further gates on the same instance.
/// </para>
/// </summary>
public interface IPipelineBehaviourFinal : IPipelineBehaviourStart;
