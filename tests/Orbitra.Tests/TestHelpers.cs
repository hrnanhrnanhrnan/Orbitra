using Orbitra.Abstractions.Dispatching;
using Orbitra.Tests.Requests;
using Orbitra.Tests.Setup;

namespace Orbitra.Tests;

internal static class TestHelpers
{
    internal static async Task<string[]> DispatchAllAndGetPipelineHits(
        this IDispatcher dispatcher,
        TestSink sink)
    {
        await Task.WhenAll(
            dispatcher.DispatchAsync(new CreateUserCommand("Robin")),
            dispatcher.DispatchAsync(new UpdateUserCommand("Robin")),
            dispatcher.DispatchAsync(new GetUserQuery(1)),
            dispatcher.DispatchAsync(new GetServiceHealthQuery())
        );

        return [.. sink.PipelineHits];
    }

    internal static async Task<string[]> DispatchAndGetHits(
        this IDispatcher dispatcher,
        TestSink sink,
        int numberOfCalls)
    {
        var query = new GetUserQuery(1);
        Task[] dispatchTasks = new Task[numberOfCalls];
        for (int i = 0; i < numberOfCalls; i++)
        {
            dispatchTasks[i] = dispatcher.DispatchAsync(query);
        }

        await Task.WhenAll(dispatchTasks);
        return [.. sink.DispatchCallHits];
    }

    internal static bool ThrowException()
        => throw new InvalidOperationException("Fail");

    internal static Task<bool> ThrowExceptionAsync()
        => Task.FromException<bool>(new InvalidOperationException("Fail"));
}
