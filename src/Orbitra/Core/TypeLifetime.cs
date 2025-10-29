namespace Orbitra.Core;

/// <summary>
/// Container-agnostic lifetime used by Orbitra to describe how services/behaviours
/// should be registered in a DI container.
/// </summary>
/// <remarks>
/// Adapters (e.g., Microsoft.Extensions.DependencyInjection, Autofac) translate these
/// values to their native lifetimes. Semantics mirror common DI concepts:
/// <list type="bullet">
///   <item><description><see cref="Singleton"/>: a single instance for the entire application.</description></item>
///   <item><description><see cref="Scoped"/>: one instance per logical scope (e.g., web request).</description></item>
///   <item><description><see cref="Transient"/>: a new instance every time the service is requested.</description></item>
/// </list>
/// </remarks>
public enum TypeLifetime
{
    /// <summary>A single instance for the entire application lifetime.</summary>
    Singleton = 0,

    /// <summary>One instance per logical scope (e.g., per web request or message handling scope).</summary>
    Scoped = 1,

    /// <summary>A new instance is created each time the service is requested.</summary>
    Transient = 2
}
