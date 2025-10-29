namespace Orbitra.Core.Attributes;

/// <summary>
/// Declares the recommended DI lifetime for a handler type.
/// </summary>
/// <remarks>
/// Container adapters and/or code generators honor this attribute when registering handlers.
/// If absent, adapters may fall back to their default lifetime (commonly <see cref="TypeLifetime.Transient"/>).
/// </remarks>
[AttributeUsage(AttributeTargets.Class, AllowMultiple = false, Inherited = false)]
public sealed class HandlerLifetimeAttribute(TypeLifetime lifetime) : Attribute
{
    public TypeLifetime Lifetime { get; } = lifetime;
}
