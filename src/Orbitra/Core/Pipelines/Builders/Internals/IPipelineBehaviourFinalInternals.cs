using Orbitra.Core.Pipelines.Abstractions;

namespace Orbitra.Core.Pipelines.Builders.Internals;

internal interface IPipelineBehaviourFinalInternals : IPipelineBehaviourFinal
{
    IPipelineBehaviourRulesInternals Internals { get; }
}
