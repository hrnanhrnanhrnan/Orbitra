using Orbitra.Core.Pipelines.Abstractions;

namespace Orbitra.Core.Pipelines.Builders.Internals;

internal interface IDispatcherConfiguratorInternals : IDispatcherConfigurator
{
    IPipelineBehaviourRulesInternals AddBehaviourRegistrationOnly(Type behaviourType);
}
