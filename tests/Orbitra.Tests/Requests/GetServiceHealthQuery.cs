using Orbitra.Abstractions.Requests;
using Orbitra.Tests.Setup;

namespace Orbitra.Tests.Requests;

internal sealed record GetServiceHealthQuery : IRequest<string>;

internal sealed class GetServiceHealthQueryHandler(TestSink sink) : IRequestHandler<GetServiceHealthQuery, string>
{
    public Task<string> HandleAsync(GetServiceHealthQuery request, CancellationToken token = default)
    {
        sink.DispatchCallHits.Enqueue($"{GetType().Name}:{request}");
        return Task.FromResult($"USER:{request}");
    }
}
