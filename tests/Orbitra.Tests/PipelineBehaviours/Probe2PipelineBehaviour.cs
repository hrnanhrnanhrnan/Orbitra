using Orbitra.Abstractions.Requests;
using Orbitra.Tests.Setup;

namespace Orbitra.Tests.PipelineBehaviours;

internal sealed class Probe2PipelineBehaviour<TReq, TRes>(TestSink sink)
    : ProbePipelineBehaviour<TReq, TRes>(sink, "Probe2")
        where TReq : IRequest<TRes>;
