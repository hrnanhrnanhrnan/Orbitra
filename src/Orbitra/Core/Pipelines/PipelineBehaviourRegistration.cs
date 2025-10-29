namespace Orbitra.Core.Pipelines;

/// <summary>
/// Data container for a single behaviour registration.
/// <para>
/// Holds selection sets and predicate delegates (sync/async, type-only/instance-aware) that are compiled
/// into fast delegates by the dispatcher. Public only for adapter interop; not intended for direct user manipulation.
/// </para>
/// </summary>
public sealed class PipelineBehaviourRegistration
{
    public Type BehaviourType { get; }

    // Populated via builders
    public HashSet<Type> Include { get; internal set; } = [];
    public HashSet<Type> Exclude { get; internal set; } = [];

    // Sync, type-only
    public List<Func<Type, bool>> WhenType { get; internal set; } = [];
    public List<Func<Type, bool>> UnlessType { get; internal set; } = [];
    public List<Func<Type, bool>> EnabledWhenType { get; internal set; } = [];

    // Sync, instance-aware
    public List<Func<Type, object, IServiceProvider, bool>> WhenAdvanced { get; internal set; } = [];
    public List<Func<Type, object, IServiceProvider, bool>> UnlessAdvanced { get; internal set; } = [];
    public List<Func<Type, object, IServiceProvider, bool>> EnabledWhenAdvanced { get; internal set; } = [];

    // Async, instance-aware (ValueTask)
    public List<Func<Type, object, IServiceProvider, ValueTask<bool>>> EnabledWhenAdvancedAsync { get; internal set; } = [];
    public List<Func<Type, object, IServiceProvider, ValueTask<bool>>> WhenAdvancedAsync { get; internal set; } = [];
    public List<Func<Type, object, IServiceProvider, ValueTask<bool>>> UnlessAdvancedAsync { get; internal set; } = [];

    // Async, type-only (ValueTask)
    public List<Func<Type, ValueTask<bool>>> EnabledWhenTypeAsync { get; internal set; } = [];
    public List<Func<Type, ValueTask<bool>>> WhenTypeAsync { get; internal set; } = [];
    public List<Func<Type, ValueTask<bool>>> UnlessTypeAsync { get; internal set; } = [];

    // Compiled delegates
    public Func<Type, bool, bool, object, IServiceProvider, bool>? Compiled { get; internal set; }
    public Func<Type, object, IServiceProvider, bool>? EnabledWhenCompiled { get; internal set; }
    public Func<Type, bool, bool, object, IServiceProvider, ValueTask<bool>>? CompiledAsync { get; internal set; }
    public Func<Type, object, IServiceProvider, ValueTask<bool>>? EnabledWhenCompiledAsync { get; internal set; }

    public BehaviourMatchMode MatchMode { get; internal set; } = BehaviourMatchMode.Always;

    // Precompiled (presence & cached arrays)
    public bool IncludesCommands { get; internal set; }
    public bool IncludesQueries { get; internal set; }
    public bool ExcludesCommands { get; internal set; }
    public bool ExcludesQueries { get; internal set; }

    public bool HasEnabledWhenType { get; internal set; }
    public bool HasEnabledWhenAdv { get; internal set; }
    public bool HasEnabledWhenAsync { get; internal set; }
    public bool HasWhenType { get; internal set; }
    public bool HasWhenAdv { get; internal set; }
    public bool HasWhenAsync { get; internal set; }
    public bool HasUnlessType { get; internal set; }
    public bool HasUnlessAdv { get; internal set; }
    public bool HasUnlessAsync { get; internal set; }

    public bool HasEnabledWhenTypeAsync { get; internal set; }
    public bool HasWhenTypeAsync { get; internal set; }
    public bool HasUnlessTypeAsync { get; internal set; }

    public bool HasIncludeExactType { get; internal set; }
    public bool HasExcludeExactType { get; internal set; }
    public bool HasIncludeAny { get; internal set; }
    public bool HasExcludeAny { get; internal set; }

    public Type[] IncludeExact { get; internal set; } = [];
    public Type[] ExcludeExact { get; internal set; } = [];

    public Func<Type, bool>[] EnabledWhenTypeArr { get; internal set; } = [];
    public Func<Type, object, IServiceProvider, bool>[] EnabledWhenAdvArr { get; internal set; } = [];
    public Func<Type, object, IServiceProvider, ValueTask<bool>>[] EnabledWhenAdvAsyncArr { get; internal set; } = [];

    public Func<Type, bool>[] WhenTypeArr { get; internal set; } = [];
    public Func<Type, object, IServiceProvider, bool>[] WhenAdvArr { get; internal set; } = [];
    public Func<Type, object, IServiceProvider, ValueTask<bool>>[] WhenAdvAsyncArr { get; internal set; } = [];

    public Func<Type, bool>[] UnlessTypeArr { get; internal set; } = [];
    public Func<Type, object, IServiceProvider, bool>[] UnlessAdvArr { get; internal set; } = [];
    public Func<Type, object, IServiceProvider, ValueTask<bool>>[] UnlessAdvAsyncArr { get; internal set; } = [];

    public Func<Type, ValueTask<bool>>[] EnabledWhenTypeAsyncArr { get; internal set; } = [];
    public Func<Type, ValueTask<bool>>[] WhenTypeAsyncArr { get; internal set; } = [];
    public Func<Type, ValueTask<bool>>[] UnlessTypeAsyncArr { get; internal set; } = [];

    internal PipelineBehaviourRegistration(Type behaviourType)
    {
        BehaviourType = behaviourType;
    }
}
