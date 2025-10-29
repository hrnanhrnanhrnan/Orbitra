using Orbitra.Abstractions.Requests;
using Orbitra.Core;
using Orbitra.Core.Attributes;

namespace Orbitra.MinimalApiSample.Commands;

internal sealed record CreateUserCommand(string UserName, bool Validate) : ICommand<string>;

[HandlerLifetime(TypeLifetime.Scoped)]
internal sealed class CreateUserCommandHandler : ICommandHandler<CreateUserCommand, string>
{
    public Task<string> HandleAsync(CreateUserCommand command, CancellationToken token = default)
        => Task.FromResult($"User {command.UserName} created!");
}
