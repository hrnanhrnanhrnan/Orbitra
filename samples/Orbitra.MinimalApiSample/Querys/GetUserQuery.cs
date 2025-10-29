using Orbitra.Abstractions.Requests;
using Orbitra.MinimalApiSample.Models;

namespace Orbitra.MinimalApiSample.Querys;

internal sealed record GetUserQuery(int Id) : IQuery<UserModel>;

internal sealed class GetUserQueryHandler : IQueryHandler<GetUserQuery, UserModel>
{
    public Task<UserModel> HandleAsync(GetUserQuery query, CancellationToken token)
        => Task.FromResult(new UserModel("Robin") { Id = query.Id });
}
