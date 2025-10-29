using Orbitra.Core.Pipelines.Abstractions;

namespace Orbitra.Core.Pipelines.Builders.Internals;

internal interface IPipelineBehaviourGatingInternals : IPipelineBehaviourGating
{
    IPipelineBehaviourFinal WhenValueTask(Func<Type, ValueTask<bool>> predicate);
    IPipelineBehaviourFinal WhenValueTask(Func<Type, object, IServiceProvider, ValueTask<bool>> predicate);
    IPipelineBehaviourFinal UnlessValueTask(Func<Type, ValueTask<bool>> predicate);
    IPipelineBehaviourFinal UnlessValueTask(Func<Type, object, IServiceProvider, ValueTask<bool>> predicate);
}
