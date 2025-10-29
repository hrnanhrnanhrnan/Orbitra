using Orbitra.Abstractions.Requests;
using Orbitra.Tests.Setup;

namespace Orbitra.Tests.PipelineBehaviours;

internal sealed class Probe3PipelineBehaviour<TReq, TRes>(TestSink sink)
    : ProbePipelineBehaviour<TReq, TRes>(sink, "Probe3")
        where TReq : IRequest<TRes>;
