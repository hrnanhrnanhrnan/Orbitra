using Orbitra.Core.Pipelines.Abstractions;

namespace Orbitra.Core.Pipelines.Builders.Internals;

internal interface IPipelineBehaviourStartInternals : IPipelineBehaviourStart
{
    IPipelineBehaviourRules EnabledWhenValueTask(Func<Type, ValueTask<bool>> predicate);
    IPipelineBehaviourRules EnabledWhenValueTask(Func<Type, object, IServiceProvider, ValueTask<bool>> predicate);
}
