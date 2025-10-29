using System.Runtime.CompilerServices;
using Orbitra.Core.Pipelines.Abstractions;
using Orbitra.Core.Pipelines.Builders.Internals;

namespace Orbitra.Core.Pipelines.Builders.Extensions;

/// <summary>
/// Extensions that add request-scoped gates and the <c>OtherwiseAll()</c> fallback to the fluent API.
/// <para>
/// <b>When</b>: fail-closed (false/exception ⇒ block). With <c>.OtherwiseAll()</c> the else branch applies to <b>all</b>.
/// <br/>
/// <b>Unless</b>: fail-open (true ⇒ block; false/exception ⇒ keep selection). Exceptions do not trigger <c>.OtherwiseAll()</c>.
/// <br/>
/// Type-only gates (<c>WhenRequestIs&lt;T&gt;</c>/<c>UnlessRequestIs&lt;T&gt;</c>) evaluate per request <see cref="Type"/> (not per instance).
/// </para>
/// </summary>
public static class PipelineBehaviourRegistrationExtensions
{
    /// <summary>
    /// Adds a type-only <b>When</b> gate that applies when the request type is exactly <typeparamref name="T"/>.
    /// <para>Fail-closed: if it does not match, behaviour is blocked; with <c>.OtherwiseAll()</c>, the else branch applies to all.</para>
    /// </summary>
    public static IPipelineBehaviourFinal WhenRequestIs<T>(this IPipelineBehaviourRules builder)
        => builder.When(static t => t == typeof(T));

    /// <summary>
    /// Adds a type-only <b>Unless</b> gate that blocks when the request type is exactly <typeparamref name="T"/>.
    /// <para>Fail-open: non-matching types (or exceptions) apply the current selection; <c>.OtherwiseAll()</c> is not triggered on exceptions.</para>
    /// </summary>
    public static IPipelineBehaviourFinal UnlessRequestIs<T>(this IPipelineBehaviourRules builder)
        => builder.Unless(static t => t == typeof(T));

    /// <summary>
    /// Adds an instance-aware <b>When</b> gate that applies only when the request is <typeparamref name="T"/> and <paramref name="predicate"/> returns <c>true</c>.
    /// <para>If the request is not <typeparamref name="T"/>, the gate evaluates to <c>false</c> (block); with <c>.OtherwiseAll()</c> the else branch applies to all.</para>
    /// </summary>
    public static IPipelineBehaviourFinal WhenRequest<T>(this IPipelineBehaviourRules builder, Func<T, bool> predicate)
        => builder.When((_, obj, _) => obj is T r && predicate(r));

    /// <summary>
    /// Instance-aware <b>When</b> with DI access. Applies when the request is <typeparamref name="T"/> and <paramref name="predicate"/> returns <c>true</c>.
    /// <para>Non-<typeparamref name="T"/> requests evaluate to <c>false</c> (block); with <c>.OtherwiseAll()</c> the else branch applies to all.</para>
    /// </summary>
    public static IPipelineBehaviourFinal WhenRequest<T>(this IPipelineBehaviourRules builder, Func<T, IServiceProvider, bool> predicate)
        => builder.When((_, obj, sp) => obj is T r && predicate(r, sp));

    /// <summary>
    /// Adds an instance-aware <b>Unless</b> gate that blocks only when the request is <typeparamref name="T"/> and <paramref name="predicate"/> returns <c>true</c>.
    /// <para>For non-<typeparamref name="T"/> requests the expression yields <c>false</c>, which for <b>Unless</b> means do <b>not</b> block (i.e., other types are unaffected).</para>
    /// </summary>
    public static IPipelineBehaviourFinal UnlessRequest<T>(this IPipelineBehaviourRules builder, Func<T, bool> predicate)
        => builder.Unless((_, obj, _) => obj is T r && predicate(r));

    /// <summary>
    /// Instance-aware <b>Unless</b> with DI access. Blocks only when the request is <typeparamref name="T"/> and <paramref name="predicate"/> returns <c>true</c>.
    /// <para>For non-<typeparamref name="T"/> requests the expression yields <c>false</c>, keeping the behaviour applied according to the current selection.</para>
    /// </summary>
    public static IPipelineBehaviourFinal UnlessRequest<T>(this IPipelineBehaviourRules builder, Func<T, IServiceProvider, bool> predicate)
        => builder.Unless((_, obj, sp) => obj is T r && predicate(r, sp));

    /// <summary>
    /// Async instance-aware <b>When</b>. Applies when the request is <typeparamref name="T"/> and the async <paramref name="predicate"/> returns <c>true</c>.
    /// <para>Non-<typeparamref name="T"/> requests produce <c>false</c> (block); with <c>.OtherwiseAll()</c> the else branch applies to all.</para>
    /// </summary>
    public static IPipelineBehaviourFinal WhenRequest<T>(
        this IPipelineBehaviourRules builder,
        Func<T, Task<bool>> predicate)

    {
        if (builder is IPipelineBehaviourGatingInternals gi)
        {
            return gi.WhenValueTask((_, obj, __) =>
                obj is T r
                    ? new ValueTask<bool>(predicate(r))
                    : ValueTask.FromResult(false));
        }

        // Fallback if custom implementation
        return builder.When((_, obj, __) =>
            obj is T r
                ? predicate(r)
                : Task.FromResult(false));

    }

    /// <summary>
    /// Async instance-aware <b>When</b> with DI access. Applies when the request is <typeparamref name="T"/> and the async <paramref name="predicate"/> returns <c>true</c>.
    /// <para>Non-<typeparamref name="T"/> requests produce <c>false</c> (block); with <c>.OtherwiseAll()</c> the else branch applies to all.</para>
    /// </summary>
    public static IPipelineBehaviourFinal WhenRequest<T>(
        this IPipelineBehaviourRules builder,
        Func<T, IServiceProvider, Task<bool>> predicate)
    {
        if (builder is IPipelineBehaviourGatingInternals gi)
        {
            return gi.WhenValueTask((_, obj, sp) =>
                obj is T r
                    ? new ValueTask<bool>(predicate(r, sp))
                    : ValueTask.FromResult(false));
        }

        // Fallback if custom implementation
        return builder.When((_, obj, sp) =>
            obj is T r
                ? predicate(r, sp)
                : Task.FromResult(false));
    }

    /// <summary>
    /// Async instance-aware <b>Unless</b>. Blocks only when the request is <typeparamref name="T"/> and the async <paramref name="predicate"/> returns <c>true</c>.
    /// <para>Non-<typeparamref name="T"/> requests produce <c>false</c>, which for <b>Unless</b> means do <b>not</b> block (keeps selection applied).</para>
    /// </summary>
    public static IPipelineBehaviourFinal UnlessRequest<T>(
        this IPipelineBehaviourRules builder,
        Func<T, Task<bool>> predicate)
    {
        if (builder is IPipelineBehaviourGatingInternals gi)
        {
            return gi.UnlessValueTask((_, obj, _) =>
            obj is T r
                ? new ValueTask<bool>(predicate(r))
                : ValueTask.FromResult(false));
        }

        // Fallback if custom implementation
        return builder.Unless((_, obj, _) =>
            obj is T r
                ? predicate(r)
                : Task.FromResult(false));
    }

    /// <summary>
    /// Async instance-aware <b>Unless</b> with DI access. Blocks only when the request is <typeparamref name="T"/> and the async <paramref name="predicate"/> returns <c>true</c>.
    /// <para>Non-<typeparamref name="T"/> requests produce <c>false</c>, so other types are not blocked by this rule.</para>
    /// </summary>
    public static IPipelineBehaviourFinal UnlessRequest<T>(
        this IPipelineBehaviourRules builder,
        Func<T, IServiceProvider, Task<bool>> predicate)
    {
        if (builder is IPipelineBehaviourGatingInternals gi)
        {
            return gi.UnlessValueTask((_, obj, sp) =>
            obj is T r
                ? new ValueTask<bool>(predicate(r, sp))
                : ValueTask.FromResult(false));
        }

        // Fallback if custom implementation
        return builder.Unless((_, obj, sp) =>
            obj is T r
                ? predicate(r, sp)
                : Task.FromResult(false));
    }

    /// <summary>
    /// Declares a fallback branch for the most recently added gate (<c>When</c> or <c>Unless</c>).
    /// <para>
    /// Must be called immediately after a gate; throws if there is no pending gate.
    /// Fallback semantics:
    /// <list type="bullet">
    ///   <item><description><b>When</b>: else = <c>!cond</c>. Exceptions are treated as <c>false</c> → else applies to <b>all</b>.</description></item>
    ///   <item><description><b>Unless</b>: else = <c>cond</c>. Exceptions do <b>not</b> trigger the fallback (remain on current selection).</description></item>
    /// </list>
    /// The fallback is implemented as a sibling registration that copies global <c>EnabledWhen*</c> context but intentionally does not copy selection,
    /// because the purpose is to apply the behaviour to <b>all</b> types in the else-branch.
    /// </para>
    /// </summary>>
    public static IPipelineBehaviourStart OtherwiseAll(
        this IPipelineBehaviourFinal builder)
    {
        var pb = ((builder as IPipelineBehaviourFinalInternals)
            ?? throw new InvalidOperationException($"{nameof(OtherwiseAll)} must be called on Orbitra's builder."))
            .Internals;

        var lastGating = pb.ConsumeLastGating();
        if (InvalidOtherwiseAllCall(lastGating))
        {
            throw new InvalidOperationException($"{nameof(OtherwiseAll)} must follow {nameof(IPipelineBehaviourGating.When)} or {nameof(IPipelineBehaviourGating.Unless)}.");
        }

        var (typeGate, advGate, advGateAsync, kind) = lastGating;


        var kindEvaluation = kind!.Value switch
        {
            GatingKind.When => (Func<bool, bool>)EvaluationForWhen,
            GatingKind.Unless => EvaluationForUnless,
            _ => throw new InvalidOperationException("Unknown gating kind.")
        };

        // Create sibling that inherits global gates but not selection, so else-branch truly means "All".
        var elseRule = (IPipelineBehaviourGatingInternals)pb.NewSiblingRegistration(copyContext: true);

        if (typeGate is not null)
        {
            elseRule.When(t =>
            {
                try
                {
                    return kindEvaluation(typeGate(t));
                }
                catch
                {
                    // When => fail-closed triggers else; Unless => no else
                    return kind == GatingKind.When;
                }
            });

            return builder;
        }

        if (advGate is not null)
        {
            elseRule.When((t, o, sp) =>
            {
                try
                {
                    return kindEvaluation(advGate(t, o, sp));
                }
                catch
                {
                    return kind == GatingKind.When;
                }
            });

            return builder;
        }

        elseRule.WhenValueTask((t, o, sp) => ElsePerRequestAsync(advGateAsync!, kindEvaluation, kind.Value, t, o, sp));
        return builder;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining | MethodImplOptions.AggressiveOptimization)]
    private static async ValueTask<bool> ElsePerRequestAsync(
        Func<Type, object, IServiceProvider, ValueTask<bool>> gate,
        Func<bool, bool> use,
        GatingKind kind,
        Type type,
        object obj,
        IServiceProvider sp)
    {
        try
        {
            var v = await gate(type, obj, sp).ConfigureAwait(false);
            return use(v);
        }
        catch
        {
            // When => fail-closed triggers else; Unless => no else
            return kind == GatingKind.When;
        }
    }

    private static bool InvalidOtherwiseAllCall(LastGating lastGating)
        => lastGating.Kind is null || (lastGating.TypeGate is null && lastGating.AdvancedGate is null && lastGating.AdvancedGateAsync is null);

    [MethodImpl(MethodImplOptions.AggressiveInlining | MethodImplOptions.AggressiveOptimization)]
    private static bool EvaluationForWhen(bool condition) => !condition;

    [MethodImpl(MethodImplOptions.AggressiveInlining | MethodImplOptions.AggressiveOptimization)]
    private static bool EvaluationForUnless(bool condition) => condition;
}
