using Orbitra.Core.Pipelines.Abstractions;

namespace Orbitra.Core.Pipelines.Builders.Internals;

internal interface IPipelineBehaviourRulesInternals : IPipelineBehaviourRules, IPipelineBehaviourGating
{
    PipelineBehaviourRegistration BehaviourRegistration { get; }

    LastGating ConsumeLastGating();

    IPipelineBehaviourRulesInternals NewSiblingRegistration(bool copyContext = false);
}
