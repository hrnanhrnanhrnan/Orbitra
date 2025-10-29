using Orbitra.Abstractions.Requests;
using Orbitra.Tests.Setup;

namespace Orbitra.Tests.Requests;

internal sealed record UpdateUserCommand(string Username) : ICommand<string>;

internal sealed class UpdateUserCommandHandler(TestSink sink) : ICommandHandler<UpdateUserCommand, string>
{
    public Task<string> HandleAsync(UpdateUserCommand command, CancellationToken token = default)
    {
        sink.DispatchCallHits.Enqueue($"{GetType().Name}:{command.Username}");
        return Task.FromResult($"UPDATED:{command.Username}");
    }
}
