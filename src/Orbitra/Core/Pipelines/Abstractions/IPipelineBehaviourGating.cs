namespace Orbitra.Core.Pipelines.Abstractions;

/// <summary>
/// Gating stage for a behaviour registration. Use <c>When(...)</c> or <c>Unless(...)</c>
/// to decide whether the behaviour applies to the current <b>selection</b>.
/// <para>
/// Semantics:
/// <list type="bullet">
///   <item><description><b>When</b> is <i>fail-closed</i>: <c>false</c> or an exception ⇒ block (0).
///   With <c>.OtherwiseAll()</c>, the else branch applies to <b>all</b> request types.
///   </description></item>
///   <item><description><b>Unless</b> is <i>fail-open</i>: <c>true</c> ⇒ block (0);
///   <c>false</c> or an exception ⇒ apply the current selection. <c>.OtherwiseAll()</c> is <b>not</b> triggered on <b>Unless</b> exceptions.
///   </description></item>
///   <item><description><b>Type-only</b> predicates (<c>Func&lt;Type,bool&gt;</c>) are evaluated per request <see cref="Type"/> (may be cached). <b>Instance-aware</b> predicates run per request instance.</description></item>
/// </list>
/// </para>
/// </summary>
public interface IPipelineBehaviourGating
{
    /// <summary>
    /// Adds a type-only <b>When</b> gate. <c>true</c> ⇒ apply selection; <c>false</c> ⇒ block.
    /// Exceptions are treated as <c>false</c> (block). With <c>.OtherwiseAll()</c>, the non-matching
    /// branch applies to all types.
    /// </summary>
    /// <param name="predicate">A predicate evaluated per request <see cref="Type"/>.</param>
    /// <returns>A final stage builder; you may optionally call <c>.OtherwiseAll()</c> next.</returns>
    IPipelineBehaviourFinal When(Func<Type, bool> predicate);

    /// <summary>
    /// Adds an instance-aware <b>When</b> gate. <c>true</c> ⇒ apply selection; <c>false</c> ⇒ block.
    /// Exceptions are treated as <c>false</c> (block). With <c>.OtherwiseAll()</c>, the non-matching
    /// branch applies to all types.
    /// </summary>
    /// <param name="predicate">
    /// A predicate that receives the request <see cref="Type"/>, the current request instance,
    /// and the <see cref="IServiceProvider"/>.
    /// </param>
    /// <returns>A final stage builder; you may optionally call <c>.OtherwiseAll()</c> next.</returns>
    IPipelineBehaviourFinal When(Func<Type, object, IServiceProvider, bool> predicate);

    /// <summary>
    /// Adds a type-only <b>When</b> gate. <c>true</c> ⇒ apply selection; <c>false</c> ⇒ block.
    /// Exceptions are treated as <c>false</c> (block). With <c>.OtherwiseAll()</c>, the non-matching
    /// branch applies to all types.
    /// </summary>
    /// <param name="predicate">A predicate evaluated per request <see cref="Type"/>.</param>
    /// <returns>A final stage builder; you may optionally call <c>.OtherwiseAll()</c> next.</returns>
    IPipelineBehaviourFinal When(Func<Type, Task<bool>> predicate);

    /// <summary>
    /// Adds an instance-aware <b>When</b> gate. <c>true</c> ⇒ apply selection; <c>false</c> ⇒ block.
    /// Exceptions are treated as <c>false</c> (block). With <c>.OtherwiseAll()</c>, the non-matching
    /// branch applies to all types.
    /// </summary>
    /// <param name="predicate">
    /// A predicate that receives the request <see cref="Type"/>, the current request instance,
    /// and the <see cref="IServiceProvider"/>.
    /// </param>
    /// <returns>A final stage builder; you may optionally call <c>.OtherwiseAll()</c> next.</returns>
    IPipelineBehaviourFinal When(Func<Type, object, IServiceProvider, Task<bool>> predicate);

    /// <summary>
    /// Adds a type-only <b>Unless</b> gate. <c>true</c> ⇒ block (0); <c>false</c> ⇒ apply selection.
    /// Exceptions are treated as <c>false</c> (do not block). <c>.OtherwiseAll()</c> is <b>not</b>
    /// triggered on exceptions.
    /// </summary>
    /// <param name="predicate">A predicate evaluated per request <see cref="Type"/>.</param>
    /// <returns>A final stage builder; you may optionally call <c>.OtherwiseAll()</c> next.</returns>
    IPipelineBehaviourFinal Unless(Func<Type, bool> predicate);

    /// <summary>
    /// Adds an instance-aware <b>Unless</b> gate. <c>true</c> ⇒ block (0); <c>false</c> ⇒ apply selection.
    /// Exceptions are treated as <c>false</c> (do not block). <c>.OtherwiseAll()</c> is <b>not</b>
    /// triggered on exceptions.
    /// </summary>
    /// <param name="predicate">
    /// A predicate that receives the request <see cref="Type"/>, the current request instance,
    /// and the <see cref="IServiceProvider"/>.
    /// </param>
    /// <returns>A final stage builder; you may optionally call <c>.OtherwiseAll()</c> next.</returns>
    IPipelineBehaviourFinal Unless(Func<Type, object, IServiceProvider, bool> predicate);

    /// <summary>
    /// Adds a type-only <b>Unless</b> gate. <c>true</c> ⇒ block (0); <c>false</c> ⇒ apply selection.
    /// Exceptions are treated as <c>false</c> (do not block). <c>.OtherwiseAll()</c> is <b>not</b>
    /// triggered on exceptions.
    /// </summary>
    /// <param name="predicate">A predicate evaluated per request <see cref="Type"/>.</param>
    /// <returns>A final stage builder; you may optionally call <c>.OtherwiseAll()</c> next.</returns>
    IPipelineBehaviourFinal Unless(Func<Type, Task<bool>> predicate);

    /// <summary>
    /// Adds an instance-aware <b>Unless</b> gate. <c>true</c> ⇒ block (0); <c>false</c> ⇒ apply selection.
    /// Exceptions are treated as <c>false</c> (do not block). <c>.OtherwiseAll()</c> is <b>not</b>
    /// triggered on exceptions.
    /// </summary>
    /// <param name="predicate">
    /// A predicate that receives the request <see cref="Type"/>, the current request instance,
    /// and the <see cref="IServiceProvider"/>.
    /// </param>
    /// <returns>A final stage builder; you may optionally call <c>.OtherwiseAll()</c> next.</returns>
    IPipelineBehaviourFinal Unless(Func<Type, object, IServiceProvider, Task<bool>> predicate);
}
