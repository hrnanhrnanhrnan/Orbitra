namespace Orbitra.Core.Pipelines.Abstractions;

/// <summary>
/// In-memory registry of behaviour registrations consumed by the dispatcher compiler/executor.
/// Keys are normalized so that open generics are grouped by their generic type definition.
/// </summary>
public interface IPipelineBehaviourRegistry
{
    /// <summary>Adds an already-created registration.</summary>
    void Add(PipelineBehaviourRegistration registration);

    /// <summary>
    /// Creates and adds a registration for the given behaviour <paramref name="BehaviourType"/> and returns it.
    /// </summary>
    PipelineBehaviourRegistration Add(Type BehaviourType);

    /// <summary>Returns a snapshot of all registrations in insertion order.</summary>
    IReadOnlyList<PipelineBehaviourRegistration> GetAll();

    /// <summary>
    /// Returns a snapshot of registrations by behaviour family (generic definition for open generics).
    /// </summary>
    IReadOnlyList<PipelineBehaviourRegistration> GetByType(Type behaviourType);
}
