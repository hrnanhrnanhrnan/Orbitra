namespace Orbitra.Core.Pipelines.Abstractions;

/// <summary>
/// Small facade to add supporting services used by behaviours in a container-agnostic way.
/// </summary>
public interface IServiceRegistratorFacade
{
    /// <summary>Adds a service mapping.</summary>
    void Add(Type serviceType, Type implementationType, TypeLifetime typeLifetime = TypeLifetime.Transient);

    /// <summary>Adds a service mapping for <typeparamref name="TService"/>.</summary>
    void Add<TService>(Type implementationType, TypeLifetime typeLifetime = TypeLifetime.Transient);

    /// <summary>Adds a service mapping from <typeparamref name="TService"/> to <typeparamref name="TImplementation"/>.</summary>
    void Add<TService, TImplementation>(TypeLifetime typeLifetime = TypeLifetime.Transient)
        where TImplementation : TService;
}
