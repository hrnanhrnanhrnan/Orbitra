using Orbitra.Abstractions.Requests;
using Orbitra.Tests.Setup;

namespace Orbitra.Tests.Requests;

internal sealed record CreateUserCommand(string Username) : ICommand<string>;

internal sealed class CreateUserCommandHandler(TestSink sink) : ICommandHandler<CreateUserCommand, string>
{
    public Task<string> HandleAsync(CreateUserCommand command, CancellationToken token = default)
    {
        sink.DispatchCallHits.Enqueue($"{GetType().Name}:{command.Username}");
        return Task.FromResult($"CREATED:{command.Username}");
    }
}
