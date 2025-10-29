using Orbitra.Abstractions.Pipelines;
using Orbitra.Core.Pipelines.Abstractions;
using Orbitra.Core.Pipelines.Builders.Internals;

namespace Orbitra.Core.Pipelines.Builders;

/// <summary>
/// Root configurator for registering pipeline behaviours with the dispatcher.
/// <para>
/// This builder wires behaviours into both:
/// </para>
/// <list type="bullet">
///   <item>
///     <description><b>DI container</b> — via a single <c>ServiceDescriptor</c> for <c>IPipelineBehaviour&lt;,&gt;</c> → <c>behaviourType</c> using the specified <see cref="TypeLifetime"/>.</description>
///   </item>
///   <item>
///     <description><b>Dispatcher registry</b> — via a <see cref="PipelineBehaviourRegistration"/> that holds selection and gating rules (compiled by the dispatcher).</description>
///   </item>
/// </list>
/// <para>
/// Behaviours execute in the order they are added. The DI registration is <b>de-duplicated</b> per behaviour
/// <i>family</i>: for open generics, de-duplication happens on the <i>generic type definition</i> (so you only get one container registration per behaviour type).
/// You can still create multiple <b>registrations</b> (e.g., for branches or different rules) without creating duplicate DI bindings.
/// </para>
/// </summary>
public sealed class DispatcherConfigurator(IServiceRegistrator services, IPipelineBehaviourRegistry registry)
        : IDispatcherConfiguratorInternals
{
    /// <summary>
    /// The underlying DI service collection used to register pipeline behaviours.
    /// </summary>
    public IServiceRegistratorFacade Services => _servicesFacade;

    /// <summary>
    /// The dispatcher’s internal behaviour registry. Exposed for internal use only.
    /// </summary>
    internal IPipelineBehaviourRegistry Registry => _registry;

    private readonly IServiceRegistrator _services = services ?? throw new ArgumentNullException(nameof(services));
    private readonly IPipelineBehaviourRegistry _registry = registry ?? throw new ArgumentNullException(nameof(registry));
    private readonly IServiceRegistratorFacade _servicesFacade = new ServiceRegistratorFacade(services);

    // Tracks DI registrations to avoid adding the same behaviour type more than once.
    // For open generics we store the generic type definition (e.g., MyBehaviour<,>).
    private readonly HashSet<Type> _registeredBehaviourTypes = [];

    /// <inheritdoc />
    /// <remarks>
    /// <para>
    /// This method always creates a new <see cref="PipelineBehaviourRegistration"/> and adds it to the dispatcher registry,
    /// then ensures there is a single DI registration for the behaviour family:
    /// </para>
    /// <list type="bullet">
    ///   <item>
    ///     <description>For open generics, de-duplicates on <c>behaviourType.GetGenericTypeDefinition()</c>.</description>
    ///   </item>
    ///   <item>
    ///     <description>For non-generics, de-duplicates on the concrete <c>behaviourType</c>.</description>
    ///   </item>
    /// </list>
    /// <para>
    /// Returns a <see cref="PipelineBehaviourRegistrationBuilder"/> to configure selection (<c>Include*</c>/<c>Exclude*</c>),
    /// gating (<c>EnabledWhen</c>, <c>When</c>/<c>Unless</c>), and optional <c>.OtherwiseAll()</c> fallback branches.
    /// </para>
    /// </remarks>
    public IPipelineBehaviourRules AddPipelineBehaviour(Type behaviourType, TypeLifetime serviceLifetime = TypeLifetime.Singleton)
    {
        ArgumentNullException.ThrowIfNull(behaviourType);

        // Always add to the in-memory registry (drives dispatcher compilation)
        var reg = new PipelineBehaviourRegistration(behaviourType);
        _registry.Add(reg);

        // Use the generic type definition for open generics to deduplicate DI registrations
        var key = behaviourType.IsGenericType
            ? behaviourType.GetGenericTypeDefinition()
            : behaviourType;

        // Add DI registration once per behaviour family
        if (_registeredBehaviourTypes.Add(key))
        {
            _services.AddOpenGeneric(typeof(IPipelineBehaviour<,>), behaviourType, serviceLifetime);
        }

        return new PipelineBehaviourRegistrationBuilder(this, reg);
    }

    /// <summary>
    /// Creates and registers a behaviour configuration entry without adding a DI registration.
    /// <para>
    /// Intended for internal scenarios (e.g., creating sibling registrations for <c>.OtherwiseAll()</c> branches)
    /// where the behaviour type is already bound in DI but another rule branch is needed.
    /// </para>
    /// </summary>
    /// <param name="behaviourType">The behaviour type to add to the registry.</param>
    /// <returns>A builder to configure the new registration.</returns>
    internal PipelineBehaviourRegistrationBuilder AddBehaviourRegistrationOnly(Type behaviourType)
    {
        var reg = _registry.Add(behaviourType);
        return new PipelineBehaviourRegistrationBuilder(this, reg);
    }

    IPipelineBehaviourRulesInternals IDispatcherConfiguratorInternals.AddBehaviourRegistrationOnly(Type behaviourType)
        => AddBehaviourRegistrationOnly(behaviourType);
}
