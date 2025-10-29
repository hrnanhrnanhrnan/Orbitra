using Orbitra.Abstractions.Requests;
using Orbitra.Tests.Setup;

namespace Orbitra.Tests.Requests;

public record GetUserQuery(int Id) : IQuery<string>;

internal sealed class GetUserQueryHandler(TestSink sink) : IQueryHandler<GetUserQuery, string>
{
    public Task<string> HandleAsync(GetUserQuery query, CancellationToken token = default)
    {
        sink.DispatchCallHits.Enqueue($"{GetType().Name}:{query.Id}");
        return Task.FromResult($"USER:{query.Id}");
    }
}
