namespace Orbitra.Core.Pipelines.Abstractions;

/// <summary>
/// Rules stage for a behaviour registration: configure <b>selection</b> and <b>global enablement</b>.
/// <para>
/// Selection defaults to “all requests” unless narrowed with <c>Include*</c> or widened with <c>Exclude*</c>.
/// EnabledWhen gates the whole behaviour registration (all rules). After selection you proceed to the gating stage.
/// </para>
/// </summary>
public interface IPipelineBehaviourRules : IPipelineBehaviourStart, IPipelineBehaviourGating
{
    /// <summary>
    /// Globally enables the behaviour when <paramref name="predicate"/> returns <c>true</c>; otherwise disables it.
    /// Exceptions are treated as <c>false</c> (disable).
    /// </summary>
    IPipelineBehaviourRules EnabledWhen(Func<Type, bool> predicate);

    /// <summary>
    /// Instance-aware variant of <see cref="EnabledWhen(Func{Type, bool})"/> with request instance and DI access.
    /// Exceptions are treated as <c>false</c> (disable).
    /// </summary>
    IPipelineBehaviourRules EnabledWhen(Func<Type, object, IServiceProvider, bool> predicate);

    /// <summary>
    /// Async variant of <see cref="EnabledWhen(Func{Type, bool})"/> (exceptions disable).
    /// </summary>
    IPipelineBehaviourRules EnabledWhen(Func<Type, Task<bool>> predicate);

    /// <summary>
    /// Async, instance-aware variant of <see cref="EnabledWhen(Func{Type, object, IServiceProvider, bool})"/> (exceptions disable).
    /// </summary>
    IPipelineBehaviourRules EnabledWhen(Func<Type, object, IServiceProvider, Task<bool>> predicate);

    /// <summary>
    /// Restricts selection to the exact request type <typeparamref name="T"/>.
    /// </summary>
    IPipelineBehaviourGating Include<T>();

    /// <summary>
    /// Restricts selection to the provided exact request <paramref name="types"/>.
    /// </summary>
    IPipelineBehaviourGating Include(params Type[] types);

    /// <summary>
    /// Restricts selection to requests implementing <c>IQuery&lt;&gt;</c>.
    /// </summary>
    IPipelineBehaviourGating IncludeQueries();

    /// <summary>
    /// Restricts selection to requests implementing <c>ICommand&lt;&gt;</c>.
    /// </summary>
    IPipelineBehaviourGating IncludeCommands();

    /// <summary>
    /// Excludes the exact request type <typeparamref name="T"/> from the current selection.
    /// </summary>
    IPipelineBehaviourGating Exclude<T>();

    /// <summary>
    /// Excludes the given exact request <paramref name="types"/> from the current selection.
    /// </summary>
    IPipelineBehaviourGating Exclude(params Type[] types);

    /// <summary>
    /// Excludes requests implementing <c>IQuery&lt;&gt;</c> from the current selection.
    /// </summary>
    IPipelineBehaviourGating ExcludeQueries();

    /// <summary>
    /// Excludes requests implementing <c>ICommand&lt;&gt;</c> from the current selection.
    /// </summary>
    IPipelineBehaviourGating ExcludeCommands();
}
