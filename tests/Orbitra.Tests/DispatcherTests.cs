using Orbitra.Tests.Requests;
using Orbitra.Tests.Setup;

namespace Orbitra.Tests;

public class DispatcherTests
{
    [Fact]
    public Task DispatchAsync_Command_Should_Use_Correct_Handler()
    {
        return TestHost.RunTest(
            async (dispatcher, sink) =>
            {
                string username = "Robin";
                var creatUserCommandRes = await dispatcher.DispatchAsync(new CreateUserCommand(username));
                var updateUserCommandRes = await dispatcher.DispatchAsync(new UpdateUserCommand(username));

                Assert.Equal($"CREATED:{username}", creatUserCommandRes);
                Assert.Equal($"UPDATED:{username}", updateUserCommandRes);

                var hits = sink.DispatchCallHits.ToArray();
                Assert.Equal(2, hits.Length);
                Assert.Contains(hits, s => s == $"{typeof(CreateUserCommandHandler).Name}:{username}");
                Assert.Contains(hits, s => s == $"{typeof(UpdateUserCommandHandler).Name}:{username}");
                Assert.DoesNotContain(hits, s => s.StartsWith($"{typeof(GetUserQueryHandler).Name}:"));
            }
        );
    }

    [Fact]
    public Task DispatchAsync_Query_Should_Use_Correct_Handler()
    {
        return TestHost.RunTest(
            async (dispatcher, sink) =>
            {
                int id = 1;
                var getUserQueryRes = await dispatcher.DispatchAsync(new GetUserQuery(id));

                Assert.Equal($"USER:{id}", getUserQueryRes);

                var hits = sink.DispatchCallHits.ToArray();
                Assert.Single(hits);
                Assert.Contains(hits, s => s == $"{typeof(GetUserQueryHandler).Name}:{id}");
                Assert.DoesNotContain(hits, s => s.StartsWith($"{typeof(CreateUserCommandHandler).Name}:"));
                Assert.DoesNotContain(hits, s => s.StartsWith($"{typeof(UpdateUserCommandHandler).Name}:"));
            }
        );
    }

    [Fact]
    public Task DispatchAsync_Query_Does_Not_Call_Wrong_Handler()
    {
        return TestHost.RunTest(
            async (dispatcher, sink) =>
            {
                int id = 1;
                var getUserQueryRes = await dispatcher.DispatchAsync(new GetUserQuery(id));

                Assert.Equal($"USER:{id}", getUserQueryRes);

                var hits = sink.DispatchCallHits.ToArray();
                Assert.Single(hits);
                Assert.Equal($"{typeof(GetUserQueryHandler).Name}:{id}", hits[0]);
            }
        );
    }

    [Fact]
    public Task DispatchAsync_Command_Does_Not_Call_Wrong_Handler()
    {
        return TestHost.RunTest(
            async (dispatcher, sink) =>
            {
                string username = "Robin";
                var createUserCommandRes = await dispatcher.DispatchAsync(new CreateUserCommand(username));

                Assert.Equal($"CREATED:{username}", createUserCommandRes);

                var hits = sink.DispatchCallHits.ToArray();
                Assert.Single(hits);
                Assert.Equal($"{typeof(CreateUserCommandHandler).Name}:{username}", hits[0]);
            }
        );
    }

    [Theory]
    [InlineData(50, 50)]
    [InlineData(100, 100)]
    public Task DispatchAsync_Should_Not_Create_Duplicate_Calls(int calls, int expectedHits)
    {
        return TestHost.RunTest(
            async (dispatcher, sink) =>
            {
                var hits = await dispatcher.DispatchAndGetHits(sink, calls);
                Assert.Equal(expectedHits, hits.Length);
            }
        );
    }
}
