using Orbitra.Abstractions.Requests;
using Orbitra.Core.Pipelines.Abstractions;
using Orbitra.Core.Pipelines.Builders.Internals;

namespace Orbitra.Core.Pipelines.Builders;

/// <summary>
/// Concrete fluent builder that backs the public pipeline registration API.
/// <para>
/// This class implements the internal capability interfaces and is surfaced externally through the
/// public stage interfaces (<c>IPipelineBehaviourStart</c>, <c>IPipelineBehaviourRules</c>,
/// <c>IPipelineBehaviourGating</c>, <c>IPipelineBehaviourFinal</c>) by way of return types.
/// </para>
/// <para>
/// The builder owns the mutable registration state and incrementally compiles rules via
/// <see cref="PipelineBehaviourCompiler"/>. ValueTask-based overloads are kept internal to enable
/// efficient async extensions without exposing them in the public contract.
/// </para>
/// </summary>
internal sealed class PipelineBehaviourRegistrationBuilder
    : IPipelineBehaviourStartInternals,
        IPipelineBehaviourRulesInternals,
        IPipelineBehaviourGatingInternals,
        IPipelineBehaviourFinalInternals
{
    private readonly PipelineBehaviourRegistration _behaviourRegistration;
    private readonly Type _behaviourType;

    private LastGating _lastGating;
    private readonly IDispatcherConfiguratorInternals _configuration;

    /// <summary>
    /// Exposes the internal rules/capabilities to the final stage implementation.
    /// </summary>
    IPipelineBehaviourRulesInternals IPipelineBehaviourFinalInternals.Internals => this;

    /// <summary>
    /// Internal access to the underlying registration for compilation/copy purposes.
    /// </summary>
    PipelineBehaviourRegistration IPipelineBehaviourRulesInternals.BehaviourRegistration => _behaviourRegistration;

    /// <summary>
    /// Creates a new builder bound to an existing registration.
    /// </summary>
    /// <param name="configuration">Dispatcher configuration (internal capability surface).</param>
    /// <param name="behaviourRegistration">The registration to continue configuring.</param>
    internal PipelineBehaviourRegistrationBuilder(IDispatcherConfiguratorInternals configuration, PipelineBehaviourRegistration behaviourRegistration)
    {
        _lastGating = new();
        _configuration = configuration;
        _behaviourRegistration = behaviourRegistration;
        _behaviourType = _behaviourRegistration.BehaviourType;
        PipelineBehaviourCompiler.Compile(_behaviourRegistration);
    }

    /// <inheritdoc/>
    public IPipelineBehaviourRules AddPipelineBehaviour(Type type, TypeLifetime serviceLifetime = TypeLifetime.Singleton)
        => _configuration.AddPipelineBehaviour(type, serviceLifetime);

    // EnabledWhen

    /// <inheritdoc/>
    public IPipelineBehaviourRules EnabledWhen(Func<Type, bool> predicate)
    {
        ValidatePredicateNotNull(predicate);
        _behaviourRegistration.EnabledWhenType.Add(predicate);
        return RecompileAndReturn();
    }

    /// <inheritdoc/>
    public IPipelineBehaviourRules EnabledWhen(Func<Type, object, IServiceProvider, bool> predicate)
    {
        ValidatePredicateNotNull(predicate);
        _behaviourRegistration.EnabledWhenAdvanced.Add(predicate);
        return RecompileAndReturn();
    }

    /// <inheritdoc/>
    public IPipelineBehaviourRules EnabledWhen(Func<Type, Task<bool>> predicate)
        => EnabledWhen(t => new ValueTask<bool>(predicate(t)));

    /// <inheritdoc/>
    public IPipelineBehaviourRules EnabledWhen(Func<Type, object, IServiceProvider, Task<bool>> predicate)
        => EnabledWhen((t, o, sp) => new ValueTask<bool>(predicate(t, o, sp)));

    /// <summary>
    /// Internal VT-native variant of <c>EnabledWhen</c> (type-only).
    /// Used by extensions to gain efficient async without exposing ValueTask publicly.
    /// </summary>
    internal IPipelineBehaviourRules EnabledWhen(Func<Type, ValueTask<bool>> predicate)
    {
        ValidatePredicateNotNull(predicate);
        _behaviourRegistration.EnabledWhenTypeAsync.Add(predicate);
        return RecompileAndReturn();
    }

    /// <summary>
    /// Internal VT-native variant of <c>EnabledWhen</c> (instance-aware).
    /// Used by extensions to gain efficient async without exposing ValueTask publicly.
    /// </summary>
    internal IPipelineBehaviourRules EnabledWhen(Func<Type, object, IServiceProvider, ValueTask<bool>> predicate)
    {
        ValidatePredicateNotNull(predicate);
        _behaviourRegistration.EnabledWhenAdvancedAsync.Add(predicate);
        return RecompileAndReturn();
    }

    // Include / Exclude

    /// <inheritdoc/>
    public IPipelineBehaviourGating Include<T>() => Include(typeof(T));

    /// <inheritdoc/>
    public IPipelineBehaviourGating Include(params Type[] types)
    {
        foreach (var type in types)
        {
            _behaviourRegistration.Include.Add(type);
        }

        return RecompileAndReturn();
    }

    /// <inheritdoc/>
    public IPipelineBehaviourGating IncludeQueries()
    {
        _behaviourRegistration.Include.Add(typeof(IQuery<>));
        return RecompileAndReturn();
    }

    /// <inheritdoc/>
    public IPipelineBehaviourGating IncludeCommands()
    {
        _behaviourRegistration.Include.Add(typeof(ICommand<>));
        return RecompileAndReturn();
    }

    /// <inheritdoc/>
    public IPipelineBehaviourGating Exclude<T>() => Exclude(typeof(T));

    /// <inheritdoc/>
    public IPipelineBehaviourGating Exclude(params Type[] types)
    {
        foreach (var type in types)
        {
            _behaviourRegistration.Exclude.Add(type);
        }

        return RecompileAndReturn();
    }

    /// <inheritdoc/>
    public IPipelineBehaviourGating ExcludeQueries()
    {
        _behaviourRegistration.Exclude.Add(typeof(IQuery<>));
        return RecompileAndReturn();
    }

    /// <inheritdoc/>
    public IPipelineBehaviourGating ExcludeCommands()
    {
        _behaviourRegistration.Exclude.Add(typeof(ICommand<>));
        return RecompileAndReturn();
    }

    // When gates

    /// <inheritdoc/>
    public IPipelineBehaviourFinal When(Func<Type, bool> predicate)
    {
        ValidatePredicateNotNull(predicate);
        _behaviourRegistration.WhenType.Add(predicate);

        _lastGating.TypeGate = predicate;
        _lastGating.AdvancedGate = null;
        _lastGating.AdvancedGateAsync = null;
        _lastGating.Kind = GatingKind.When;
        return RecompileAndReturn();
    }

    /// <inheritdoc/>
    public IPipelineBehaviourFinal When(Func<Type, object, IServiceProvider, bool> predicate)
    {
        ValidatePredicateNotNull(predicate);
        _behaviourRegistration.WhenAdvanced.Add(predicate);
        _lastGating.AdvancedGate = predicate;
        _lastGating.TypeGate = null;
        _lastGating.AdvancedGateAsync = null;
        _lastGating.Kind = GatingKind.When;
        return RecompileAndReturn();
    }

    /// <inheritdoc/>
    public IPipelineBehaviourFinal When(Func<Type, Task<bool>> predicate)
        => When(t => new ValueTask<bool>(predicate(t)));

    /// <inheritdoc/>
    public IPipelineBehaviourFinal When(Func<Type, object, IServiceProvider, Task<bool>> predicate)
        => When((t, o, sp) => new ValueTask<bool>(predicate(t, o, sp)));

    /// <summary>
    /// Internal VT-native variant of <c>When</c> (type-only).
    /// Marks the last gate as async so <c>OtherwiseAll()</c> can compute the else-branch correctly.
    /// </summary>
    internal IPipelineBehaviourFinal When(Func<Type, ValueTask<bool>> predicate)
    {
        ValidatePredicateNotNull(predicate);
        _behaviourRegistration.WhenTypeAsync.Add(predicate);
        _lastGating.AdvancedGateAsync = (t, _, __) => predicate(t);
        _lastGating.TypeGate = null;
        _lastGating.AdvancedGate = null;
        _lastGating.Kind = GatingKind.When;
        return RecompileAndReturn();
    }

    /// <summary>
    /// Internal VT-native variant of <c>When</c> (instance-aware).
    /// Marks the last gate as async so <c>OtherwiseAll()</c> can compute the else-branch correctly.
    /// </summary>
    internal IPipelineBehaviourFinal When(Func<Type, object, IServiceProvider, ValueTask<bool>> predicate)
    {
        ValidatePredicateNotNull(predicate);
        _behaviourRegistration.WhenAdvancedAsync.Add(predicate);
        _lastGating.AdvancedGateAsync = predicate;
        _lastGating.TypeGate = null;
        _lastGating.AdvancedGate = null;
        _lastGating.Kind = GatingKind.When;
        return RecompileAndReturn();
    }

    // Unless gates

    /// <inheritdoc/>
    public IPipelineBehaviourFinal Unless(Func<Type, bool> predicate)
    {
        ValidatePredicateNotNull(predicate);
        _behaviourRegistration.UnlessType.Add(predicate);
        _lastGating.TypeGate = predicate;
        _lastGating.AdvancedGate = null;
        _lastGating.AdvancedGateAsync = null;
        _lastGating.Kind = GatingKind.Unless;
        return RecompileAndReturn();
    }

    /// <inheritdoc/>
    public IPipelineBehaviourFinal Unless(Func<Type, object, IServiceProvider, bool> predicate)
    {
        ValidatePredicateNotNull(predicate);
        _behaviourRegistration.UnlessAdvanced.Add(predicate);
        _lastGating.AdvancedGate = predicate;
        _lastGating.TypeGate = null;
        _lastGating.AdvancedGateAsync = null;
        _lastGating.Kind = GatingKind.Unless;
        return RecompileAndReturn();
    }

    /// <inheritdoc/>
    public IPipelineBehaviourFinal Unless(Func<Type, Task<bool>> predicate)
        => Unless(t => new ValueTask<bool>(predicate(t)));

    /// <inheritdoc/>
    public IPipelineBehaviourFinal Unless(Func<Type, object, IServiceProvider, Task<bool>> predicate)
        => Unless((t, o, sp) => new ValueTask<bool>(predicate(t, o, sp)));

    /// <summary>
    /// Internal VT-native variant of <c>Unless</c> (type-only).
    /// Marks the last gate as async so <c>OtherwiseAll()</c> can compute the else-branch correctly.
    /// </summary>
    internal IPipelineBehaviourFinal Unless(Func<Type, ValueTask<bool>> predicate)
    {
        ValidatePredicateNotNull(predicate);
        _behaviourRegistration.UnlessTypeAsync.Add(predicate);
        _lastGating.AdvancedGateAsync = (t, _, __) => predicate(t);
        _lastGating.TypeGate = null;
        _lastGating.AdvancedGate = null;
        _lastGating.Kind = GatingKind.Unless;
        return RecompileAndReturn();
    }

    /// <summary>
    /// Internal VT-native variant of <c>Unless</c> (instance-aware).
    /// Marks the last gate as async so <c>OtherwiseAll()</c> can compute the else-branch correctly.
    /// </summary>
    internal IPipelineBehaviourFinal Unless(Func<Type, object, IServiceProvider, ValueTask<bool>> predicate)
    {
        ValidatePredicateNotNull(predicate);
        _behaviourRegistration.UnlessAdvancedAsync.Add(predicate);
        _lastGating.AdvancedGateAsync = predicate;
        _lastGating.TypeGate = null;
        _lastGating.AdvancedGate = null;
        _lastGating.Kind = GatingKind.Unless;
        return RecompileAndReturn();
    }

    /// <summary>
    /// Consumes and clears the most recently added gate so that <c>OtherwiseAll()</c> can derive its else-branch.
    /// </summary>
    internal LastGating ConsumeLastGating()
    {
        var lastGating = _lastGating;
        _lastGating.TypeGate = null;
        _lastGating.AdvancedGate = null;
        _lastGating.AdvancedGateAsync = null;
        _lastGating.Kind = null;
        return lastGating;
    }

    /// <summary>
    /// Creates a sibling registration (optionally copying global <c>EnabledWhen*</c> context) without adding a new DI binding.
    /// Used by <c>OtherwiseAll()</c> to materialize the else-branch.
    /// </summary>
    /// <param name="copyContext">If <c>true</c>, copies global enablement rules; selection is not copied.</param>
    internal IPipelineBehaviourRulesInternals NewSiblingRegistration(bool copyContext = false)
    {
        var sib = _configuration.AddBehaviourRegistrationOnly(_behaviourType);
        if (copyContext)
        {
            CopyContextTo(sib);
        }

        return sib;
    }

    /// <summary>
    /// Copies global enablement context to another registration builder (selection is intentionally not copied).
    /// </summary>
    private void CopyContextTo(IPipelineBehaviourRulesInternals builder)
    {
        if (_behaviourRegistration.EnabledWhenType.Count > 0)
        {
            builder.BehaviourRegistration.EnabledWhenType.AddRange(_behaviourRegistration.EnabledWhenType);
        }

        if (_behaviourRegistration.EnabledWhenAdvanced.Count > 0)
        {
            builder.BehaviourRegistration.EnabledWhenAdvanced.AddRange(_behaviourRegistration.EnabledWhenAdvanced);
        }

        if (_behaviourRegistration.EnabledWhenAdvancedAsync.Count > 0)
        {
            builder.BehaviourRegistration.EnabledWhenAdvancedAsync.AddRange(_behaviourRegistration.EnabledWhenAdvancedAsync);
        }

        if (_behaviourRegistration.EnabledWhenTypeAsync.Count > 0)
        {
            builder.BehaviourRegistration.EnabledWhenTypeAsync.AddRange(_behaviourRegistration.EnabledWhenTypeAsync);
        }
    }

    /// <summary>
    /// Throws if the provided predicate/delegate is <c>null</c>.
    /// </summary>
    private static void ValidatePredicateNotNull<TPredicate>(TPredicate? predicate)
        => ArgumentNullException.ThrowIfNull(predicate, nameof(predicate));

    /// <summary>
    /// Recompiles the registration and returns <c>this</c> for fluent chaining.
    /// </summary>
    private PipelineBehaviourRegistrationBuilder RecompileAndReturn()
    {
        PipelineBehaviourCompiler.Compile(_behaviourRegistration);
        return this;
    }

    // Internal forwards
    IPipelineBehaviourRules IPipelineBehaviourStartInternals.EnabledWhenValueTask(Func<Type, ValueTask<bool>> predicate)
        => EnabledWhen(predicate);

    IPipelineBehaviourRules IPipelineBehaviourStartInternals.EnabledWhenValueTask(Func<Type, object, IServiceProvider, ValueTask<bool>> predicate)
        => EnabledWhen(predicate);

    IPipelineBehaviourFinal IPipelineBehaviourGatingInternals.WhenValueTask(Func<Type, ValueTask<bool>> predicate)
        => When(predicate);

    IPipelineBehaviourFinal IPipelineBehaviourGatingInternals.WhenValueTask(Func<Type, object, IServiceProvider, ValueTask<bool>> predicate)
        => When(predicate);

    IPipelineBehaviourFinal IPipelineBehaviourGatingInternals.UnlessValueTask(Func<Type, ValueTask<bool>> predicate)
        => Unless(predicate);

    IPipelineBehaviourFinal IPipelineBehaviourGatingInternals.UnlessValueTask(Func<Type, object, IServiceProvider, ValueTask<bool>> predicate)
        => Unless(predicate);

    LastGating IPipelineBehaviourRulesInternals.ConsumeLastGating()
        => ConsumeLastGating();

    IPipelineBehaviourRulesInternals IPipelineBehaviourRulesInternals.NewSiblingRegistration(bool copyContext)
        => NewSiblingRegistration(copyContext);
}
