using Orbitra.Tests.PipelineBehaviours;
using Orbitra.Tests.Setup;

namespace Orbitra.Tests;

public class PipelineBehaviourEnabledWhenTests
{
    [Theory]
    [InlineData(false, 0)]
    [InlineData(true, 4)]
    public Task EnabledWhen_Should_Gate_Entire_Chain(bool enabled, int expectedHits)
    {
        return TestHost.RunTest(
            builder =>
            {
                builder.AddPipelineBehaviour(typeof(ProbePipelineBehaviour<,>))
                    .EnabledWhen(_ => enabled);
            },
            async (dispatcher, sink) =>
            {
                var hits = await TestHelpers.DispatchAllAndGetPipelineHits(dispatcher, sink);
                Assert.Equal(expectedHits, hits.Length);
            }
        );
    }

    [Theory]
    [InlineData(false, 0)]
    [InlineData(true, 4)]
    public Task EnabledWhen_Async_Should_Gate_Entire_Chain(bool enabled, int expectedHits)
    {
        return TestHost.RunTest(
            builder =>
            {
                builder.AddPipelineBehaviour(typeof(ProbePipelineBehaviour<,>))
                    .EnabledWhen((_, __, ___) => Task.FromResult(enabled));
            },
            async (dispatcher, sink) =>
            {
                var hits = await TestHelpers.DispatchAllAndGetPipelineHits(dispatcher, sink);
                Assert.Equal(expectedHits, hits.Length);
            }
        );
    }

    [Theory]
    [InlineData(false, 0)]
    [InlineData(true, 4)]
    public Task EnabledWhen_Advanced_Should_Gate_Entire_Chain(bool enabled, int expectedHits)
    {
        return TestHost.RunTest(
            builder =>
            {
                builder.AddPipelineBehaviour(typeof(ProbePipelineBehaviour<,>))
                    .EnabledWhen((t, obj, sp) => enabled);
            },
            async (dispatcher, sink) =>
            {
                var hits = await TestHelpers.DispatchAllAndGetPipelineHits(dispatcher, sink);
                Assert.Equal(expectedHits, hits.Length);
            }
        );
    }

    [Theory]
    [InlineData(false, 0)]
    [InlineData(true, 4)]
    public Task EnabledWhen_Async_Advanced_Should_Gate_Entire_Chain(bool enabled, int expectedHits)
    {
        return TestHost.RunTest(
            builder =>
            {
                builder.AddPipelineBehaviour(typeof(ProbePipelineBehaviour<,>))
                    .EnabledWhen((t, obj, sp) => Task.FromResult(enabled));
            },
            async (dispatcher, sink) =>
            {
                var hits = await TestHelpers.DispatchAllAndGetPipelineHits(dispatcher, sink);
                Assert.Equal(expectedHits, hits.Length);
            }
        );
    }
}
