using Orbitra.Tests.PipelineBehaviours;
using Orbitra.Tests.Requests;
using Orbitra.Tests.Setup;

namespace Orbitra.Tests;

public class RegisterPipelineBehaviourTests
{
    [Fact]
    public Task Registered_Pipeline_Should_Run_Only_That_Pipeline()
    {
        return TestHost.RunTest(
            builder => builder.AddPipelineBehaviour(typeof(ProbePipelineBehaviour<,>)),
            async (dispatcher, sink) =>
            {
                var queryRes = await dispatcher.DispatchAsync(new GetUserQuery(1));

                var hits = sink.PipelineHits.ToArray();
                Assert.Single(hits);
                Assert.Equal("Probe:GetUserQuery", hits[0]);
            }
        );
    }

    [Fact]
    public Task Registered_Pipelines_Should_Run_In_Order_Registered()
    {
        return TestHost.RunTest(
            builder =>
            {
                builder
                    .AddPipelineBehaviour(typeof(Probe2PipelineBehaviour<,>))
                    .AddPipelineBehaviour(typeof(ProbePipelineBehaviour<,>));
            },
            async (dispatcher, sink) =>
            {
                var queryRes = await dispatcher.DispatchAsync(new GetUserQuery(1));

                var hits = sink.PipelineHits.ToArray();

                Assert.Equal(2, hits.Length);
                Assert.Equal("Probe2:GetUserQuery", hits[0]);
                Assert.Equal("Probe:GetUserQuery", hits[1]);
            }
        );
    }

    [Fact]
    public Task No_Registered_Pipeline_Should_Not_Run_Any_Pipeline()
    {
        return TestHost.RunTest(
            async (dispatcher, sink) =>
            {
                var commandRes = await dispatcher.DispatchAsync(new CreateUserCommand("Robin"));
                var queryRes = await dispatcher.DispatchAsync(new GetUserQuery(1));

                var hits = sink.PipelineHits.ToArray();
                Assert.Empty(hits);
            }
        );
    }
}
