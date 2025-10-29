using Orbitra.Core.Pipelines.Builders.Extensions;
using Orbitra.Tests.PipelineBehaviours;
using Orbitra.Tests.Requests;
using Orbitra.Tests.Setup;

namespace Orbitra.Tests;

public class PipelineBehaviourWhenTests
{
    [Theory]
    [InlineData(true, 4)]
    [InlineData(false, 0)]
    public Task When_Should_Run_For_All_When_True_Otherwise_For_None(bool predicate, int expectedHits)
    {
        return TestHost.RunTest(
            builder =>
            {
                builder.AddPipelineBehaviour(typeof(ProbePipelineBehaviour<,>))
                    .When(_ => predicate);
            },
            async (dispatcher, sink) =>
            {
                var hits = await TestHelpers.DispatchAllAndGetPipelineHits(dispatcher, sink);
                Assert.Equal(expectedHits, hits.Length);
            }
        );
    }

    [Theory]
    [InlineData(true, 4)]
    [InlineData(false, 0)]
    public Task When_Async_Should_Run_For_All_When_True_Otherwise_For_None(bool predicate, int expectedHits)
    {
        return TestHost.RunTest(
            builder =>
            {
                builder.AddPipelineBehaviour(typeof(ProbePipelineBehaviour<,>))
                    .When(_ => Task.FromResult(predicate));
            },
            async (dispatcher, sink) =>
            {
                var hits = await TestHelpers.DispatchAllAndGetPipelineHits(dispatcher, sink);
                Assert.Equal(expectedHits, hits.Length);
            }
        );
    }

    [Fact]
    public Task When_Advanced_Predicate_Should_Apply_Only_For_Specific_Request()
    {
        return TestHost.RunTest(
            builder =>
            {
                builder.AddPipelineBehaviour(typeof(ProbeGetUserQueryPipelineBehaviour<,>))
                    .When((t, obj, sp) => obj is GetUserQuery q && q.Id == 42);
            },
            async (dispatcher, sink) =>
            {
                await dispatcher.DispatchAsync(new GetUserQuery(41));
                await dispatcher.DispatchAsync(new GetUserQuery(42));
                var hits = sink.PipelineHits.ToArray();
                Assert.Single(hits);
                Assert.Contains(hits, hit => hit.Contains("42"));
                Assert.DoesNotContain(hits, hit => hit.Contains("41"));
            });
    }

    [Theory]
    [InlineData(true, 4)]
    [InlineData(false, 0)]
    public Task When_Async_Advanced_Should_Run_For_All_When_True_Otherwise_For_None(bool predicate, int expectedHits)
    {
        return TestHost.RunTest(
            builder =>
            {
                builder.AddPipelineBehaviour(typeof(ProbePipelineBehaviour<,>))
                    .When((t, obj, sp) => Task.FromResult(predicate));
            },
            async (dispatcher, sink) =>
            {
                var hits = await TestHelpers.DispatchAllAndGetPipelineHits(dispatcher, sink);
                Assert.Equal(expectedHits, hits.Length);
            }
        );
    }


    [Fact]
    public Task When_Async_Advanced_Predicate_Should_Apply_Only_For_Specific_Request()
    {
        return TestHost.RunTest(
            builder =>
            {
                builder.AddPipelineBehaviour(typeof(ProbeGetUserQueryPipelineBehaviour<,>))
                    .When((t, obj, sp) => Task.FromResult(obj is GetUserQuery q && q.Id == 42));
            },
            async (dispatcher, sink) =>
            {
                await dispatcher.DispatchAsync(new GetUserQuery(41));
                await dispatcher.DispatchAsync(new GetUserQuery(42));
                var hits = sink.PipelineHits.ToArray();
                Assert.Single(hits);
                Assert.Contains(hits, hit => hit.Contains("42"));
                Assert.DoesNotContain(hits, hit => hit.Contains("41"));
            });
    }

    [Fact]
    public Task WhenRequestIs_Should_Run_Only_For_Specified_Type()
    {
        return TestHost.RunTest(
            builder =>
            {
                builder.AddPipelineBehaviour(typeof(ProbePipelineBehaviour<,>))
                    .WhenRequestIs<GetUserQuery>();
            },
            async (dispatcher, sink) =>
            {
                var hits = await TestHelpers.DispatchAllAndGetPipelineHits(dispatcher, sink);
                Assert.Single(hits);
                Assert.Contains(hits, s => s.StartsWith("Probe:GetUserQuery"));
                Assert.DoesNotContain(hits, s => s.StartsWith("Probe:CreateUserCommand"));
                Assert.DoesNotContain(hits, s => s.StartsWith("Probe:UpdateUserCommand"));
                Assert.DoesNotContain(hits, s => s.StartsWith("Probe:GetServiceHealthQuery"));
            }
        );
    }

    [Theory]
    [InlineData(true, 1)]
    [InlineData(false, 0)]
    public Task WhenRequest_Should_Run_Only_For_Specified_Type_When_Predicate_Is_True_Otherwise_For_None(bool predicate, int expectedHits)
    {
        return TestHost.RunTest(
            builder =>
            {
                builder.AddPipelineBehaviour(typeof(ProbePipelineBehaviour<,>))
                    .WhenRequest<GetUserQuery>(_ => predicate);
            },
            async (dispatcher, sink) =>
            {
                var hits = await TestHelpers.DispatchAllAndGetPipelineHits(dispatcher, sink);
                Assert.Equal(expectedHits, hits.Length);
            }
        );
    }

    [Theory]
    [InlineData(true, 1)]
    [InlineData(false, 0)]
    public Task WhenRequest_Async_Should_Run_Only_For_Specified_Type_When_Predicate_Is_True_Otherwise_For_None(bool predicate, int expectedHits)
    {
        return TestHost.RunTest(
            builder =>
            {
                builder.AddPipelineBehaviour(typeof(ProbePipelineBehaviour<,>))
                    .WhenRequest<GetUserQuery>(_ => Task.FromResult(predicate));
            },
            async (dispatcher, sink) =>
            {
                var hits = await TestHelpers.DispatchAllAndGetPipelineHits(dispatcher, sink);
                Assert.Equal(expectedHits, hits.Length);
            }
        );
    }

    [Fact]
    public Task When_With_ExceptionPredicate_Should_Not_Apply()
    {
        return TestHost.RunTest(
            builder =>
            {
                builder.AddPipelineBehaviour(typeof(ProbePipelineBehaviour<,>))
                    .When(_ => TestHelpers.ThrowException());
            },
            async (dispatcher, sink) =>
            {
                var hits = await dispatcher.DispatchAllAndGetPipelineHits(sink);
                Assert.Empty(hits);
            });
    }

    [Fact]
    public Task When_Async_With_ExceptionPredicate_Should_Not_Apply()
    {
        return TestHost.RunTest(
            builder =>
            {
                builder.AddPipelineBehaviour(typeof(ProbePipelineBehaviour<,>))
                    .When(_ => TestHelpers.ThrowExceptionAsync());
            },
            async (dispatcher, sink) =>
            {
                var hits = await dispatcher.DispatchAllAndGetPipelineHits(sink);
                Assert.Empty(hits);
            });
    }

    [Fact]
    public Task WhenAdvanced_With_ExceptionPredicate_Should_Not_Apply()
    {
        return TestHost.RunTest(
            builder =>
            {
                builder.AddPipelineBehaviour(typeof(ProbePipelineBehaviour<,>))
                    .When((_, __, ___) => TestHelpers.ThrowException());
            },
            async (dispatcher, sink) =>
            {
                var hits = await dispatcher.DispatchAllAndGetPipelineHits(sink);
                Assert.Empty(hits);
            });
    }

    [Fact]
    public Task WhenAdvanced_Async_With_ExceptionPredicate_Should_Not_Apply()
    {
        return TestHost.RunTest(
            builder =>
            {
                builder.AddPipelineBehaviour(typeof(ProbePipelineBehaviour<,>))
                    .When((_, __, ___) => TestHelpers.ThrowExceptionAsync());
            },
            async (dispatcher, sink) =>
            {
                var hits = await dispatcher.DispatchAllAndGetPipelineHits(sink);
                Assert.Empty(hits);
            });
    }

    [Fact]
    public Task WhenRequest_With_ExceptionPredicate_Should_Not_Apply()
    {
        return TestHost.RunTest(
            builder =>
            {
                builder.AddPipelineBehaviour(typeof(ProbePipelineBehaviour<,>))
                    .WhenRequest<GetUserQuery>(_ => TestHelpers.ThrowException());
            },
            async (dispatcher, sink) =>
            {
                var hits = await dispatcher.DispatchAllAndGetPipelineHits(sink);
                Assert.Empty(hits);
            }
        );
    }

    [Fact]
    public Task WhenRequest_Async_With_ExceptionPredicate_Should_Not_Apply()
    {
        return TestHost.RunTest(
            builder =>
            {
                builder.AddPipelineBehaviour(typeof(ProbePipelineBehaviour<,>))
                    .WhenRequest<GetUserQuery>(_ => TestHelpers.ThrowExceptionAsync());
            },
            async (dispatcher, sink) =>
            {
                var hits = await dispatcher.DispatchAllAndGetPipelineHits(sink);
                Assert.Empty(hits);
            }
        );
    }

    [Fact]
    public Task WhenRequestElseAll_Async_With_ExceptionPredicate_Should_Not_Apply()
    {
        return TestHost.RunTest(
            builder =>
            {
                builder.AddPipelineBehaviour(typeof(ProbePipelineBehaviour<,>))
                    .WhenRequest<GetUserQuery>(_ => TestHelpers.ThrowExceptionAsync());
            },
            async (dispatcher, sink) =>
            {
                var hits = await dispatcher.DispatchAllAndGetPipelineHits(sink);
                Assert.Empty(hits);
            }
        );
    }
}
