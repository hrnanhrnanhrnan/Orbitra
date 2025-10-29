using Orbitra.Core.Pipelines.Abstractions;

namespace Orbitra.Core.Pipelines;

/// <summary>
/// Thread-safe in-memory store for pipeline behaviour registrations.
/// <para>
/// Open generic behaviour types are normalized to their generic type definition so that
/// e.g. <c>ProbeBehaviour&lt;,&gt;</c> registrations are grouped under a single key.
/// </para>
/// </summary>
public sealed class PipelineBehaviourRegistry : IPipelineBehaviourRegistry
{
    private readonly object _gate = new();
    private readonly List<PipelineBehaviourRegistration> _all = [];
    private readonly Dictionary<Type, List<PipelineBehaviourRegistration>> _byType = [];

    public PipelineBehaviourRegistration Add(Type behaviourType)
    {
        ArgumentNullException.ThrowIfNull(behaviourType);
        var reg = new PipelineBehaviourRegistration(behaviourType);
        Add(reg);
        return reg;
    }

    public void Add(PipelineBehaviourRegistration registration)
    {
        ArgumentNullException.ThrowIfNull(registration);

        var key = NormalizeKey(registration.BehaviourType);

        lock (_gate)
        {
            _all.Add(registration);
            if (!_byType.TryGetValue(key, out var list))
            {
                list = [];
                _byType[key] = list;
            }
            list.Add(registration);
        }
    }

    public IReadOnlyList<PipelineBehaviourRegistration> GetAll()
    {
        lock (_gate)
        {
            return _all.Count == 0
                ? []
                : [.. _all];
        }
    }

    public IReadOnlyList<PipelineBehaviourRegistration> GetByType(Type behaviourType)
    {
        ArgumentNullException.ThrowIfNull(behaviourType);
        var key = NormalizeKey(behaviourType);

        lock (_gate)
        {
            if (_byType.TryGetValue(key, out var list) && list.Count > 0)
            {
                return [.. list];
            }

            return [];
        }
    }

    private static Type NormalizeKey(Type behaviourType)
        => behaviourType.IsGenericType
            ? behaviourType.GetGenericTypeDefinition()
            : behaviourType;
}
