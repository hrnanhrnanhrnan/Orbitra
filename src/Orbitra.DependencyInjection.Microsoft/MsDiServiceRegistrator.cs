using Orbitra.Core;
using Orbitra.Core.Pipelines.Abstractions;
using Microsoft.Extensions.DependencyInjection;

namespace Orbitra.DependencyInjection.Microsoft;

/// <summary>
/// Minimal Microsoft.Extensions.DependencyInjection adapter for Orbitra.
/// Binds open generic pipeline behaviours into the DI container using the requested lifetime.
/// </summary>
public sealed class MsDiServiceRegistrator(IServiceCollection services) : IServiceRegistrator
{
    /// <inheritdoc />
    public void AddOpenGeneric(Type serviceOpenGeneric, Type implementation, TypeLifetime lifetime)
    {
        services.Add(new ServiceDescriptor(serviceOpenGeneric, implementation, MapLifetime(lifetime)));
    }

    /// <summary>
    /// Maps Orbitra's <see cref="TypeLifetime"/> to <see cref="ServiceLifetime"/>.
    /// </summary>
    private static ServiceLifetime MapLifetime(TypeLifetime lifetime)
        => lifetime switch
        {
            TypeLifetime.Scoped => ServiceLifetime.Scoped,
            TypeLifetime.Transient => ServiceLifetime.Transient,
            TypeLifetime.Singleton => ServiceLifetime.Singleton,
            _ => ServiceLifetime.Singleton
        };
}
