using Orbitra.Tests.PipelineBehaviours;
using Orbitra.Tests.Requests;
using Orbitra.Tests.Setup;

namespace Orbitra.Tests;

public class PipelineBehaviourIncludeTests
{
    [Theory]
    [InlineData(typeof(GetUserQuery), "Probe:GetUserQuery", "Probe:CreateUserCommand")]
    [InlineData(typeof(CreateUserCommand), "Probe:CreateUserCommand", "Probe:GetUserQuery")]
    public Task Include_Should_Run_Only_For_Included_Request(Type includedRequest, string expectedHit, string expectedNotToHit)
    {
        return TestHost.RunTest(
            builder =>
            {
                builder.AddPipelineBehaviour(typeof(ProbePipelineBehaviour<,>))
                    .Include(includedRequest);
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
    public Task Include_T_Should_Run_Only_For_Included_Request()
    {
        return TestHost.RunTest(
            builder =>
            {
                builder.AddPipelineBehaviour(typeof(ProbePipelineBehaviour<,>))
                    .Include<GetUserQuery>();
            },
            async (dispatcher, sink) =>
            {
                var hits = await TestHelpers.DispatchAllAndGetPipelineHits(dispatcher, sink);

                Assert.Contains(hits, s => s.StartsWith("Probe:GetUserQuery"));
                Assert.DoesNotContain(hits, s => s.StartsWith("Probe:CreateUserCommand"));
                Assert.DoesNotContain(hits, s => s.StartsWith("Probe:UpdateUserCommand"));
                Assert.DoesNotContain(hits, s => s.StartsWith("Probe:GetServiceHealthQuery"));
            }
        );
    }

    [Fact]
    public Task Include_Should_Run_Only_For_Included_Requests()
    {
        return TestHost.RunTest(
            builder =>
            {
                builder.AddPipelineBehaviour(typeof(ProbePipelineBehaviour<,>))
                    .Include(typeof(GetUserQuery), typeof(CreateUserCommand));
            },
            async (dispatcher, sink) =>
            {
                var hits = await TestHelpers.DispatchAllAndGetPipelineHits(dispatcher, sink);

                Assert.Contains(hits, s => s.StartsWith("Probe:CreateUserCommand"));
                Assert.Contains(hits, s => s.StartsWith("Probe:GetUserQuery"));
                Assert.DoesNotContain(hits, s => s.StartsWith("Probe:UpdateUserCommand"));
                Assert.DoesNotContain(hits, s => s.StartsWith("Probe:GetServiceHealthQuery"));
            }
        );
    }

    [Fact]
    public Task IncludeCommands_Should_Run_Only_For_Commands()
    {
        return TestHost.RunTest(
            builder =>
            {
                builder.AddPipelineBehaviour(typeof(ProbePipelineBehaviour<,>))
                    .IncludeCommands();
            },
            async (dispatcher, sink) =>
            {
                var hits = await TestHelpers.DispatchAllAndGetPipelineHits(dispatcher, sink);

                Assert.Contains(hits, s => s.StartsWith("Probe:CreateUserCommand"));
                Assert.Contains(hits, s => s.StartsWith("Probe:UpdateUserCommand"));
                Assert.DoesNotContain(hits, s => s.StartsWith("Probe:GetUserQuery"));
                Assert.DoesNotContain(hits, s => s.StartsWith("Probe:GetServiceHealthQuery"));
            }
        );
    }

    [Fact]
    public Task IncludeQueries_Should_Run_Only_For_Queries()
    {
        return TestHost.RunTest(
            builder =>
            {
                builder.AddPipelineBehaviour(typeof(ProbePipelineBehaviour<,>))
                    .IncludeQueries();
            },
            async (dispatcher, sink) =>
            {
                var hits = await TestHelpers.DispatchAllAndGetPipelineHits(dispatcher, sink);

                Assert.Contains(hits, s => s.StartsWith("Probe:GetUserQuery"));
                Assert.DoesNotContain(hits, s => s.StartsWith("Probe:CreateUserCommand"));
                Assert.DoesNotContain(hits, s => s.StartsWith("Probe:UpdateUserCommand"));
                Assert.DoesNotContain(hits, s => s.StartsWith("Probe:GetServiceHealthQuery"));
            }
        );
    }
}
