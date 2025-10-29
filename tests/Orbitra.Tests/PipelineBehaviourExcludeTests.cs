using Orbitra.Tests.PipelineBehaviours;
using Orbitra.Tests.Requests;
using Orbitra.Tests.Setup;

namespace Orbitra.Tests;

public class PipelineBehaviourExcludeTests
{
    [Theory]
    [InlineData(typeof(GetUserQuery), "Probe:CreateUserCommand", "Probe:GetUserQuery")]
    [InlineData(typeof(CreateUserCommand), "Probe:GetUserQuery", "Probe:CreateUserCommand")]
    public Task Exclude_Should_Not_Run_For_Excluded_Request(Type excludedRequest, string expectedHit, string expectedNotToHit)
    {
        return TestHost.RunTest(
            builder =>
            {
                builder.AddPipelineBehaviour(typeof(ProbePipelineBehaviour<,>))
                    .Exclude(excludedRequest);
            },
            async (dispatcher, sink) =>
            {
                var commandRes = await dispatcher.DispatchAsync(new CreateUserCommand("Robin"));
                var queryRes = await dispatcher.DispatchAsync(new GetUserQuery(1));

                var hits = sink.PipelineHits.ToArray();

                Assert.Contains(hits, s => s.StartsWith(expectedHit));
                Assert.DoesNotContain(hits, s => s.StartsWith(expectedNotToHit));
            }
        );
    }

    [Fact]
    public Task Exclude_T_Should_Not_Run_For_Excluded_Requests()
    {
        return TestHost.RunTest(
            builder =>
            {
                builder.AddPipelineBehaviour(typeof(ProbePipelineBehaviour<,>))
                    .Exclude<GetUserQuery>();
            },
            async (dispatcher, sink) =>
            {
                var hits = await TestHelpers.DispatchAllAndGetPipelineHits(dispatcher, sink);

                Assert.Contains(hits, s => s.StartsWith("Probe:UpdateUserCommand"));
                Assert.Contains(hits, s => s.StartsWith("Probe:CreateUserCommand"));
                Assert.Contains(hits, s => s.StartsWith("Probe:GetServiceHealthQuery"));
                Assert.DoesNotContain(hits, s => s.StartsWith("Probe:GetUserQuery"));
            }
        );
    }

    [Fact]
    public Task Exclude_Should_Not_Run_For_Excluded_Requests()
    {
        return TestHost.RunTest(
            builder =>
            {
                builder.AddPipelineBehaviour(typeof(ProbePipelineBehaviour<,>))
                    .Exclude(typeof(GetUserQuery), typeof(GetServiceHealthQuery));
            },
            async (dispatcher, sink) =>
            {
                var hits = await TestHelpers.DispatchAllAndGetPipelineHits(dispatcher, sink);

                Assert.Contains(hits, s => s.StartsWith("Probe:UpdateUserCommand"));
                Assert.Contains(hits, s => s.StartsWith("Probe:CreateUserCommand"));
                Assert.DoesNotContain(hits, s => s.StartsWith("Probe:GetServiceHealthQuery"));
                Assert.DoesNotContain(hits, s => s.StartsWith("Probe:GetUserQuery"));
            }
        );
    }

    [Fact]
    public Task ExcludeCommands_Should_Not_Run_For_Commands()
    {
        return TestHost.RunTest(
            builder =>
            {
                builder.AddPipelineBehaviour(typeof(ProbePipelineBehaviour<,>))
                    .ExcludeCommands();
            },
            async (dispatcher, sink) =>
            {
                var hits = await TestHelpers.DispatchAllAndGetPipelineHits(dispatcher, sink);

                Assert.Contains(hits, s => s.StartsWith("Probe:GetServiceHealthQuery"));
                Assert.Contains(hits, s => s.StartsWith("Probe:GetUserQuery"));
                Assert.DoesNotContain(hits, s => s.StartsWith("Probe:CreateUserCommand"));
                Assert.DoesNotContain(hits, s => s.StartsWith("Probe:UpdateUserCommand"));
            }
        );
    }

    [Fact]
    public Task ExcludeQueries_Should_Not_Run_For_Queries()
    {
        return TestHost.RunTest(
            builder =>
            {
                builder.AddPipelineBehaviour(typeof(ProbePipelineBehaviour<,>))
                    .ExcludeQueries();
            },
            async (dispatcher, sink) =>
            {
                var hits = await TestHelpers.DispatchAllAndGetPipelineHits(dispatcher, sink);

                Assert.Contains(hits, s => s.StartsWith("Probe:GetServiceHealthQuery"));
                Assert.Contains(hits, s => s.StartsWith("Probe:CreateUserCommand"));
                Assert.Contains(hits, s => s.StartsWith("Probe:UpdateUserCommand"));
                Assert.DoesNotContain(hits, s => s.StartsWith("Probe:GetUserQuery"));
            }
        );
    }
}
