using Orbitra.Core.Pipelines.Abstractions;

namespace Orbitra.Core.Pipelines.Builders;

internal sealed class ServiceRegistratorFacade(IServiceRegistrator services) : IServiceRegistratorFacade
{
    public void Add(Type serviceType, Type implementationType, TypeLifetime typeLifetime = TypeLifetime.Transient)
        => services.AddOpenGeneric(serviceType, implementationType, typeLifetime);

    public void Add<TService>(Type implementationType, TypeLifetime typeLifetime = TypeLifetime.Transient)
        => services.AddOpenGeneric(typeof(TService), implementationType, typeLifetime);

    public void Add<TService, TImplementation>(TypeLifetime typeLifetime = TypeLifetime.Transient)
        where TImplementation : TService
        => services.AddOpenGeneric(typeof(TService), typeof(TImplementation), typeLifetime);
}
