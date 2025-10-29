namespace Orbitra.Core.Pipelines.Abstractions;

/// <summary>
/// Starting stage for registering a pipeline behaviour type.
/// </summary>
public interface IPipelineBehaviourStart
{
    /// <summary>
    /// Adds a pipeline behaviour type and returns the <b>rules stage</b> to configure it.
    /// <para>
    /// Behaviour registrations execute in the order they are added. The DI registration for a
    /// behaviour family is added once (deduplicated); for open generics the generic type definition
    /// is used. Multiple logical registrations (e.g. branches via gates) can still be created.
    /// </para>
    /// </summary>
    /// <param name="type">Concrete behaviour type (e.g. <c>typeof(LoggingBehaviour&lt;,&gt;)</c>).</param>
    /// <param name="serviceLifetime">Container-agnostic lifetime (defaults to <see cref="TypeLifetime.Singleton"/>).</param>
    /// <returns>The rules stage to continue configuring selection and gates.</returns>
    IPipelineBehaviourRules AddPipelineBehaviour(
        Type type,
        TypeLifetime serviceLifetime = TypeLifetime.Singleton);
}
