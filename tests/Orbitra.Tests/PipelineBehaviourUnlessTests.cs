using Orbitra.Core.Pipelines.Builders.Extensions;
using Orbitra.Tests.PipelineBehaviours;
using Orbitra.Tests.Requests;
using Orbitra.Tests.Setup;

namespace Orbitra.Tests;

public class PipelineBehaviourUnlessTests
{
    [Theory]
    [InlineData(true, 0)]
    [InlineData(false, 4)]
    public Task Unless_Should_Run_For_None_When_True_Otherwise_For_All(bool predicate, int expectedHits)
    {
        return TestHost.RunTest(
            builder =>
            {
                builder.AddPipelineBehaviour(typeof(ProbePipelineBehaviour<,>))
                    .Unless(_ => predicate);
            },
            async (dispatcher, sink) =>
            {
                var hits = await TestHelpers.DispatchAllAndGetPipelineHits(dispatcher, sink);
                Assert.Equal(expectedHits, hits.Length);
            }
        );
    }

    [Theory]
    [InlineData(true, 0)]
    [InlineData(false, 4)]
    public Task Unless_Async_Should_Run_For_None_When_True_Otherwise_For_All(bool predicate, int expectedHits)
    {
        return TestHost.RunTest(
            builder =>
            {
                builder.AddPipelineBehaviour(typeof(ProbePipelineBehaviour<,>))
                    .Unless(_ => Task.FromResult(predicate));
            },
            async (dispatcher, sink) =>
            {
                var hits = await TestHelpers.DispatchAllAndGetPipelineHits(dispatcher, sink);
                Assert.Equal(expectedHits, hits.Length);
            }
        );
    }

    [Fact]
    public Task UnlessRequestIs_Should_Run_For_All_Except_For_Specified_Type()
    {
        return TestHost.RunTest(
            builder =>
            {
                builder.AddPipelineBehaviour(typeof(ProbePipelineBehaviour<,>))
                    .UnlessRequestIs<GetUserQuery>();
            },
            async (dispatcher, sink) =>
            {
                var hits = await TestHelpers.DispatchAllAndGetPipelineHits(dispatcher, sink);
                Assert.Equal(3, hits.Length);
                Assert.Contains(hits, s => s.StartsWith("Probe:CreateUserCommand"));
                Assert.Contains(hits, s => s.StartsWith("Probe:UpdateUserCommand"));
                Assert.Contains(hits, s => s.StartsWith("Probe:GetServiceHealthQuery"));
                Assert.DoesNotContain(hits, s => s.StartsWith("Probe:GetUserQuery"));
            }
        );
    }

    [Theory]
    [InlineData(true, 3)]
    [InlineData(false, 4)]
    public Task UnlessRequest_Should_Run_For_All_Except_Specified_Type_When_Predicate_Is_True_Otherwise_For_All(bool predicate, int expectedHits)
    {
        return TestHost.RunTest(
            builder =>
            {
                builder.AddPipelineBehaviour(typeof(ProbePipelineBehaviour<,>))
                    .UnlessRequest<GetUserQuery>(_ => predicate);
            },
            async (dispatcher, sink) =>
            {
                var hits = await TestHelpers.DispatchAllAndGetPipelineHits(dispatcher, sink);
                Assert.Equal(expectedHits, hits.Length);
            }
        );
    }

    [Theory]
    [InlineData(true, 3)]
    [InlineData(false, 4)]
    public Task UnlessRequest_Async_Should_Run_For_All_Except_Specified_Type_When_Predicate_Is_True_Otherwise_For_None(bool predicate, int expectedHits)
    {
        return TestHost.RunTest(
            builder =>
            {
                builder.AddPipelineBehaviour(typeof(ProbePipelineBehaviour<,>))
                    .UnlessRequest<GetUserQuery>(_ => Task.FromResult(predicate));
            },
            async (dispatcher, sink) =>
            {
                var hits = await TestHelpers.DispatchAllAndGetPipelineHits(dispatcher, sink);
                Assert.Equal(expectedHits, hits.Length);
            }
        );
    }

    [Fact]
    public Task Unless_Advanced_Predicate_Should_Apply_For_All_Except_For_Specific_Request()
    {
        return TestHost.RunTest(
            builder =>
            {
                builder.AddPipelineBehaviour(typeof(ProbeGetUserQueryPipelineBehaviour<,>))
                    .Unless((t, obj, sp) => obj is GetUserQuery q && q.Id == 42);
            },
            async (dispatcher, sink) =>
            {
                await dispatcher.DispatchAsync(new GetUserQuery(41));
                await dispatcher.DispatchAsync(new GetUserQuery(42));
                await dispatcher.DispatchAsync(new GetUserQuery(43));
                var hits = sink.PipelineHits.ToArray();
                Assert.Equal(2, hits.Length);
                Assert.Contains(hits, hit => hit.Contains("41"));
                Assert.Contains(hits, hit => hit.Contains("43"));
                Assert.DoesNotContain(hits, hit => hit.Contains("42"));
            });
    }

    [Fact]
    public Task Unless_Async_Advanced_Predicate_Should_Apply_For_All_Except_For_Specific_Request()
    {
        return TestHost.RunTest(
            builder =>
            {
                builder.AddPipelineBehaviour(typeof(ProbeGetUserQueryPipelineBehaviour<,>))
                    .Unless((t, obj, sp) => Task.FromResult(obj is GetUserQuery q && q.Id == 42));
            },
            async (dispatcher, sink) =>
            {
                await dispatcher.DispatchAsync(new GetUserQuery(41));
                await dispatcher.DispatchAsync(new GetUserQuery(42));
                await dispatcher.DispatchAsync(new GetUserQuery(43));
                var hits = sink.PipelineHits.ToArray();
                Assert.Equal(2, hits.Length);
                Assert.Contains(hits, hit => hit.Contains("41"));
                Assert.Contains(hits, hit => hit.Contains("43"));
                Assert.DoesNotContain(hits, hit => hit.Contains("42"));
            });
    }


    [Fact]
    public Task Unless_With_ExceptionPredicate_Should_Not_Block_All()
    {
        return TestHost.RunTest(
            builder =>
            {
                builder.AddPipelineBehaviour(typeof(ProbePipelineBehaviour<,>))
                    .Unless(_ => TestHelpers.ThrowException());
            },
            async (dispatcher, sink) =>
            {
                var hits = await dispatcher.DispatchAllAndGetPipelineHits(sink);
                Assert.Equal(4, hits.Length);
            });
    }

    [Fact]
    public Task Unless_Async_With_ExceptionPredicate_Should_Not_Block_All()
    {
        return TestHost.RunTest(
            builder =>
            {
                builder.AddPipelineBehaviour(typeof(ProbePipelineBehaviour<,>))
                    .Unless(_ => TestHelpers.ThrowExceptionAsync());
            },
            async (dispatcher, sink) =>
            {
                var hits = await dispatcher.DispatchAllAndGetPipelineHits(sink);
                Assert.Equal(4, hits.Length);
            });
    }

    [Fact]
    public Task UnlessAdvanced_With_ExceptionPredicate_Should_Not_Block_All()
    {
        return TestHost.RunTest(
            builder =>
            {
                builder.AddPipelineBehaviour(typeof(ProbePipelineBehaviour<,>))
                    .Unless((_, __, ___) => TestHelpers.ThrowException());
            },
            async (dispatcher, sink) =>
            {
                var hits = await dispatcher.DispatchAllAndGetPipelineHits(sink);
                Assert.Equal(4, hits.Length);
            });
    }

    [Fact]
    public Task UnlessAdvanced_Async_With_ExceptionPredicate_Should_Not_Block_All()
    {
        return TestHost.RunTest(
            builder =>
            {
                builder.AddPipelineBehaviour(typeof(ProbePipelineBehaviour<,>))
                    .Unless((_, __, ___) => TestHelpers.ThrowExceptionAsync());
            },
            async (dispatcher, sink) =>
            {
                var hits = await dispatcher.DispatchAllAndGetPipelineHits(sink);
                Assert.Equal(4, hits.Length);
            });
    }

    [Fact]
    public Task UnlessRequest_With_ExceptionPredicate_Should_Not_Block_All()
    {
        return TestHost.RunTest(
            builder =>
            {
                builder.AddPipelineBehaviour(typeof(ProbePipelineBehaviour<,>))
                    .UnlessRequest<GetUserQuery>(_ => TestHelpers.ThrowException());
            },
            async (dispatcher, sink) =>
            {
                var hits = await dispatcher.DispatchAllAndGetPipelineHits(sink);
                Assert.Equal(4, hits.Length);
            }
        );
    }

    [Fact]
    public Task UnlessRequest_Async_With_ExceptionPredicate_Should_Not_Block_All()
    {
        return TestHost.RunTest(
            builder =>
            {
                builder.AddPipelineBehaviour(typeof(ProbePipelineBehaviour<,>))
                    .UnlessRequest<GetUserQuery>(_ => TestHelpers.ThrowExceptionAsync());
            },
            async (dispatcher, sink) =>
            {
                var hits = await dispatcher.DispatchAllAndGetPipelineHits(sink);
                Assert.Equal(4, hits.Length);
            }
        );
    }

    [Fact]
    public Task UnlessRequestElseAll_Async_With_ExceptionPredicate_Should_Not_Block_All()
    {
        return TestHost.RunTest(
            builder =>
            {
                builder.AddPipelineBehaviour(typeof(ProbePipelineBehaviour<,>))
                    .UnlessRequest<GetUserQuery>(_ => TestHelpers.ThrowExceptionAsync());
            },
            async (dispatcher, sink) =>
            {
                var hits = await dispatcher.DispatchAllAndGetPipelineHits(sink);
                Assert.Equal(4, hits.Length);
            }
        );
    }
}
