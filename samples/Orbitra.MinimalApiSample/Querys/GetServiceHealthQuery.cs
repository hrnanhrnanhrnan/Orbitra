using Orbitra.Abstractions.Requests;
using Orbitra.MinimalApiSample.Models;

namespace Orbitra.MinimalApiSample.Querys;

internal sealed record GetServiceHealthQuery : IQuery<ServiceHealthModel>;

internal sealed class GetServiceHealthQueryHandler : IQueryHandler<GetServiceHealthQuery, ServiceHealthModel>
{
    public Task<ServiceHealthModel> HandleAsync(GetServiceHealthQuery query, CancellationToken token = default)
        => Task.FromResult(new ServiceHealthModel(ServiceHealthStatus.Good));
}
