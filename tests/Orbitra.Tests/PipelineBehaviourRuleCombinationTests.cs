using Orbitra.Core.Pipelines.Abstractions;
using Orbitra.Core.Pipelines.Builders.Extensions;
using Orbitra.Tests.PipelineBehaviours;
using Orbitra.Tests.Requests;
using Orbitra.Tests.Setup;

namespace Orbitra.Tests;

public class PipelineBehaviourRuleCombinationTests
{
    // =====================================================================================
    // 1) URVAL + GATE (INGEN FALLBACK)
    // =====================================================================================

    [Theory]
    [InlineData(true, 1)]
    [InlineData(false, 0)]
    public Task Include_SingleType_When_Sync_NoFallback_AppliesIncludedWhenTrue_OtherwiseNone(bool predicate, int expectedHits)
    {
        return TestHost.RunTest(
            builder =>
            {
                builder.AddPipelineBehaviour(typeof(ProbePipelineBehaviour<,>))
                    .Include<GetUserQuery>()
                    .When(_ => predicate);
            },
            async (dispatcher, sink) =>
            {
                var hits = await dispatcher.DispatchAllAndGetPipelineHits(sink);
                Assert.Equal(expectedHits, hits.Length);
            });
    }

    [Theory]
    [InlineData(true, 1)]
    [InlineData(false, 0)]
    public Task Include_SingleType_When_Async_NoFallback_AppliesIncludedWhenTrue_OtherwiseNone(bool predicate, int expectedHits)
    {
        return TestHost.RunTest(
            builder =>
            {
                builder.AddPipelineBehaviour(typeof(ProbePipelineBehaviour<,>))
                    .Include<GetUserQuery>()
                    .When(_ => Task.FromResult(predicate));
            },
            async (dispatcher, sink) =>
            {
                var hits = await dispatcher.DispatchAllAndGetPipelineHits(sink);
                Assert.Equal(expectedHits, hits.Length);
            });
    }

    [Theory]
    [InlineData(true, 0)]
    [InlineData(false, 2)]
    public Task Include_TwoTypes_Unless_Sync_NoFallback_AppliesIncludedWhenFalse_OtherwiseNone(bool predicate, int expectedHits)
    {
        return TestHost.RunTest(
            builder =>
            {
                builder.AddPipelineBehaviour(typeof(ProbePipelineBehaviour<,>))
                    .Include(typeof(CreateUserCommand), typeof(GetUserQuery))
                    .Unless(_ => predicate);
            },
            async (dispatcher, sink) =>
            {
                var hits = await dispatcher.DispatchAllAndGetPipelineHits(sink);
                Assert.Equal(expectedHits, hits.Length);
            });
    }

    [Theory]
    [InlineData(true, 0)]
    [InlineData(false, 2)]
    public Task Include_TwoTypes_Unless_Async_NoFallback_AppliesIncludedWhenFalse_OtherwiseNone(bool predicate, int expectedHits)
    {
        return TestHost.RunTest(
            builder =>
            {
                builder.AddPipelineBehaviour(typeof(ProbePipelineBehaviour<,>))
                    .Include(typeof(CreateUserCommand), typeof(GetUserQuery))
                    .Unless(_ => Task.FromResult(predicate));
            },
            async (dispatcher, sink) =>
            {
                var hits = await dispatcher.DispatchAllAndGetPipelineHits(sink);
                Assert.Equal(expectedHits, hits.Length);
            });
    }

    [Theory]
    [InlineData(true, 3)]
    [InlineData(false, 0)]
    public Task Exclude_SingleType_When_Sync_NoFallback_AppliesNotExcludedWhenTrue_OtherwiseNone(bool predicate, int expectedHits)
    {
        return TestHost.RunTest(
            builder =>
            {
                builder.AddPipelineBehaviour(typeof(ProbePipelineBehaviour<,>))
                    .Exclude<CreateUserCommand>()
                    .When(_ => predicate);
            },
            async (dispatcher, sink) =>
            {
                var hits = await dispatcher.DispatchAllAndGetPipelineHits(sink);
                Assert.Equal(expectedHits, hits.Length);
            });
    }

    [Theory]
    [InlineData(true, 3)]
    [InlineData(false, 0)]
    public Task Exclude_SingleType_When_Async_NoFallback_AppliesNotExcludedWhenTrue_OtherwiseNone(bool predicate, int expectedHits)
    {
        return TestHost.RunTest(
            builder =>
            {
                builder.AddPipelineBehaviour(typeof(ProbePipelineBehaviour<,>))
                    .Exclude<CreateUserCommand>()
                    .When(_ => Task.FromResult(predicate));
            },
            async (dispatcher, sink) =>
            {
                var hits = await dispatcher.DispatchAllAndGetPipelineHits(sink);
                Assert.Equal(expectedHits, hits.Length);
            });
    }

    [Theory]
    [InlineData(true, 0)]
    [InlineData(false, 2)]
    public Task Exclude_TwoTypes_Unless_Sync_NoFallback_AppliesNotExcludedWhenTrue_OtherwiseNone(bool predicate, int expectedHits)
    {
        return TestHost.RunTest(
            builder =>
            {
                builder.AddPipelineBehaviour(typeof(ProbePipelineBehaviour<,>))
                    .Exclude(typeof(CreateUserCommand), typeof(GetUserQuery))
                    .Unless(_ => predicate);
            },
            async (dispatcher, sink) =>
            {
                var hits = await dispatcher.DispatchAllAndGetPipelineHits(sink);
                Assert.Equal(expectedHits, hits.Length);
            });
    }

    [Theory]
    [InlineData(true, 0)]
    [InlineData(false, 2)]
    public Task Exclude_TwoTypes_Unless_Async_NoFallback_AppliesNotExcludedWhenTrue_OtherwiseNone(bool predicate, int expectedHits)
    {
        return TestHost.RunTest(
            builder =>
            {
                builder.AddPipelineBehaviour(typeof(ProbePipelineBehaviour<,>))
                    .Exclude(typeof(CreateUserCommand), typeof(GetUserQuery))
                    .Unless(_ => Task.FromResult(predicate));
            },
            async (dispatcher, sink) =>
            {
                var hits = await dispatcher.DispatchAllAndGetPipelineHits(sink);
                Assert.Equal(expectedHits, hits.Length);
            });
    }

    [Theory]
    [InlineData(true, 1)]
    [InlineData(false, 0)]
    public Task IncludeQueries_When_Sync_NoFallback_AppliesQueriesWhenTrue_OtherwiseNone(bool predicate, int expectedHits)
    {
        return TestHost.RunTest(
            builder =>
            {
                builder.AddPipelineBehaviour(typeof(ProbePipelineBehaviour<,>))
                    .IncludeQueries()
                    .When(_ => predicate);
            },
            async (dispatcher, sink) =>
            {
                var hits = await dispatcher.DispatchAllAndGetPipelineHits(sink);
                Assert.Equal(expectedHits, hits.Length);
            });
    }

    [Theory]
    [InlineData(true, 1)]
    [InlineData(false, 0)]
    public Task IncludeQueries_When_Async_NoFallback_AppliesQueriesWhenTrue_OtherwiseNone(bool predicate, int expectedHits)
    {
        return TestHost.RunTest(
            builder =>
            {
                builder.AddPipelineBehaviour(typeof(ProbePipelineBehaviour<,>))
                    .IncludeQueries()
                    .When(_ => Task.FromResult(predicate));
            },
            async (dispatcher, sink) =>
            {
                var hits = await dispatcher.DispatchAllAndGetPipelineHits(sink);
                Assert.Equal(expectedHits, hits.Length);
            });
    }

    [Theory]
    [InlineData(true, 2)]
    [InlineData(false, 0)]
    public Task IncludeCommands_When_Sync_NoFallback_AppliesCommandsWhenTrue_OtherwiseNone(bool predicate, int expectedHits)
    {
        return TestHost.RunTest(
            builder =>
            {
                builder.AddPipelineBehaviour(typeof(ProbePipelineBehaviour<,>))
                    .IncludeCommands()
                    .When(_ => predicate);
            },
            async (dispatcher, sink) =>
            {
                var hits = await dispatcher.DispatchAllAndGetPipelineHits(sink);
                Assert.Equal(expectedHits, hits.Length);
            });
    }

    [Theory]
    [InlineData(true, 2)]
    [InlineData(false, 0)]
    public Task IncludeCommands_When_Async_NoFallback_AppliesCommandsWhenTrue_OtherwiseNone(bool predicate, int expectedHits)
    {
        return TestHost.RunTest(
            builder =>
            {
                builder.AddPipelineBehaviour(typeof(ProbePipelineBehaviour<,>))
                    .IncludeCommands()
                    .When(_ => Task.FromResult(predicate));
            },
            async (dispatcher, sink) =>
            {
                var hits = await dispatcher.DispatchAllAndGetPipelineHits(sink);
                Assert.Equal(expectedHits, hits.Length);
            });
    }

    [Theory]
    [InlineData(true, 0)]
    [InlineData(false, 2)]
    public Task IncludeCommands_Unless_Sync_NoFallback_AppliesCommandsWhenFalse_OtherwiseNone(bool predicate, int expectedHits)
    {
        return TestHost.RunTest(
            builder =>
            {
                builder.AddPipelineBehaviour(typeof(ProbePipelineBehaviour<,>))
                    .IncludeCommands()
                    .Unless(_ => predicate);
            },
            async (dispatcher, sink) =>
            {
                var hits = await dispatcher.DispatchAllAndGetPipelineHits(sink);
                Assert.Equal(expectedHits, hits.Length);
            });
    }

    [Theory]
    [InlineData(true, 0)]
    [InlineData(false, 2)]
    public Task IncludeCommands_Unless_Async_NoFallback_AppliesCommandsWhenFalse_OtherwiseNone(bool predicate, int expectedHits)
    {
        return TestHost.RunTest(
            builder =>
            {
                builder.AddPipelineBehaviour(typeof(ProbePipelineBehaviour<,>))
                    .IncludeCommands()
                    .Unless(_ => Task.FromResult(predicate));
            },
            async (dispatcher, sink) =>
            {
                var hits = await dispatcher.DispatchAllAndGetPipelineHits(sink);
                Assert.Equal(expectedHits, hits.Length);
            });
    }

    // =====================================================================================
    // 2) URVAL + GATE + OTHERWISEALL (FALLBACK)
    // =====================================================================================

    [Theory]
    [InlineData(true, 1)]
    [InlineData(false, 4)]
    public Task IncludeQueries_When_Sync_OtherwiseAll_QueriesWhenTrue_ElseAll(bool predicate, int expectedHits)
    {
        return TestHost.RunTest(
            builder =>
            {
                builder.AddPipelineBehaviour(typeof(ProbePipelineBehaviour<,>))
                    .IncludeQueries()
                    .When(_ => predicate)
                    .OtherwiseAll();
            },
            async (dispatcher, sink) =>
            {
                var hits = await dispatcher.DispatchAllAndGetPipelineHits(sink);
                Assert.Equal(expectedHits, hits.Length);
            });
    }

    [Theory]
    [InlineData(true, 1)]
    [InlineData(false, 4)]
    public Task IncludeQueries_When_Async_OtherwiseAll_QueriesWhenTrue_ElseAll(bool predicate, int expectedHits)
    {
        return TestHost.RunTest(
            builder =>
            {
                builder.AddPipelineBehaviour(typeof(ProbePipelineBehaviour<,>))
                    .IncludeQueries()
                    .When(_ => Task.FromResult(predicate))
                    .OtherwiseAll();
            },
            async (dispatcher, sink) =>
            {
                var hits = await dispatcher.DispatchAllAndGetPipelineHits(sink);
                Assert.Equal(expectedHits, hits.Length);
            });
    }

    [Theory]
    [InlineData(true, 4)]
    [InlineData(false, 1)]
    public Task IncludeQueries_Unless_Sync_OtherwiseAll_AllWhenTrue_ElseQueries(bool predicate, int expectedHits)
    {
        return TestHost.RunTest(
            builder =>
            {
                builder.AddPipelineBehaviour(typeof(ProbePipelineBehaviour<,>))
                    .IncludeQueries()
                    .Unless(_ => predicate)
                    .OtherwiseAll();
            },
            async (dispatcher, sink) =>
            {
                var hits = await dispatcher.DispatchAllAndGetPipelineHits(sink);
                Assert.Equal(expectedHits, hits.Length);
            });
    }

    [Theory]
    [InlineData(true, 4)]
    [InlineData(false, 1)]
    public Task IncludeQueries_Unless_Async_OtherwiseAll_AllWhenTrue_ElseQueries(bool predicate, int expectedHits)
    {
        return TestHost.RunTest(
            builder =>
            {
                builder.AddPipelineBehaviour(typeof(ProbePipelineBehaviour<,>))
                    .IncludeQueries()
                    .Unless(_ => Task.FromResult(predicate))
                    .OtherwiseAll();
            },
            async (dispatcher, sink) =>
            {
                var hits = await dispatcher.DispatchAllAndGetPipelineHits(sink);
                Assert.Equal(expectedHits, hits.Length);
            });
    }

    [Theory]
    [InlineData(true, 2)]
    [InlineData(false, 4)]
    public Task IncludeCommands_When_Sync_OtherwiseAll_CommandsWhenTrue_ElseAll(bool predicate, int expectedHits)
    {
        return TestHost.RunTest(
            builder =>
            {
                builder.AddPipelineBehaviour(typeof(ProbePipelineBehaviour<,>))
                    .IncludeCommands()
                    .When(_ => predicate)
                    .OtherwiseAll();
            },
            async (dispatcher, sink) =>
            {
                var hits = await dispatcher.DispatchAllAndGetPipelineHits(sink);
                Assert.Equal(expectedHits, hits.Length);
            });
    }

    [Theory]
    [InlineData(true, 2)]
    [InlineData(false, 4)]
    public Task IncludeCommands_When_Async_OtherwiseAll_CommandsWhenTrue_ElseAll(bool predicate, int expectedHits)
    {
        return TestHost.RunTest(
            builder =>
            {
                builder.AddPipelineBehaviour(typeof(ProbePipelineBehaviour<,>))
                    .IncludeCommands()
                    .When(_ => Task.FromResult(predicate))
                    .OtherwiseAll();
            },
            async (dispatcher, sink) =>
            {
                var hits = await dispatcher.DispatchAllAndGetPipelineHits(sink);
                Assert.Equal(expectedHits, hits.Length);
            });
    }

    [Theory]
    [InlineData(true, 4)]
    [InlineData(false, 2)]
    public Task IncludeCommands_Unless_Sync_OtherwiseAll_AllWhenTrue_ElseCommands(bool predicate, int expectedHits)
    {
        return TestHost.RunTest(
            builder =>
            {
                builder.AddPipelineBehaviour(typeof(ProbePipelineBehaviour<,>))
                    .IncludeCommands()
                    .Unless(_ => predicate)
                    .OtherwiseAll();
            },
            async (dispatcher, sink) =>
            {
                var hits = await dispatcher.DispatchAllAndGetPipelineHits(sink);
                Assert.Equal(expectedHits, hits.Length);
            });
    }

    [Theory]
    [InlineData(true, 4)]
    [InlineData(false, 2)]
    public Task IncludeCommands_Unless_Async_OtherwiseAll_AllWhenTrue_ElseCommands(bool predicate, int expectedHits)
    {
        return TestHost.RunTest(
            builder =>
            {
                builder.AddPipelineBehaviour(typeof(ProbePipelineBehaviour<,>))
                    .IncludeCommands()
                    .Unless(_ => Task.FromResult(predicate))
                    .OtherwiseAll();
            },
            async (dispatcher, sink) =>
            {
                var hits = await dispatcher.DispatchAllAndGetPipelineHits(sink);
                Assert.Equal(expectedHits, hits.Length);
            });
    }

    [Theory]
    [InlineData(true, 3)]
    [InlineData(false, 4)]
    public Task ExcludeQueries_When_Sync_OtherwiseAll_NotQueriesWhenTrue_ElseAll(bool predicate, int expectedHits)
    {
        return TestHost.RunTest(
            builder =>
            {
                builder.AddPipelineBehaviour(typeof(ProbePipelineBehaviour<,>))
                    .ExcludeQueries()
                    .When(_ => predicate)
                    .OtherwiseAll();
            },
            async (dispatcher, sink) =>
            {
                var hits = await dispatcher.DispatchAllAndGetPipelineHits(sink);
                Assert.Equal(expectedHits, hits.Length);
            });
    }

    [Theory]
    [InlineData(true, 3)]
    [InlineData(false, 4)]
    public Task ExcludeQueries_When_Async_OtherwiseAll_NotQueriesWhenTrue_ElseAll(bool predicate, int expectedHits)
    {
        return TestHost.RunTest(
            builder =>
            {
                builder.AddPipelineBehaviour(typeof(ProbePipelineBehaviour<,>))
                    .ExcludeQueries()
                    .When(_ => Task.FromResult(predicate))
                    .OtherwiseAll();
            },
            async (dispatcher, sink) =>
            {
                var hits = await dispatcher.DispatchAllAndGetPipelineHits(sink);
                Assert.Equal(expectedHits, hits.Length);
            });
    }

    [Theory]
    [InlineData(true, 4)]
    [InlineData(false, 3)]
    public Task ExcludeQueries_Unless_Sync_OtherwiseAll_AllWhenTrue_ElseNotQueries(bool predicate, int expectedHits)
    {
        return TestHost.RunTest(
            builder =>
            {
                builder.AddPipelineBehaviour(typeof(ProbePipelineBehaviour<,>))
                    .ExcludeQueries()
                    .Unless(_ => predicate)
                    .OtherwiseAll();
            },
            async (dispatcher, sink) =>
            {
                var hits = await dispatcher.DispatchAllAndGetPipelineHits(sink);
                Assert.Equal(expectedHits, hits.Length);
            });
    }

    [Theory]
    [InlineData(true, 4)]
    [InlineData(false, 3)]
    public Task ExcludeQueries_Unless_Async_OtherwiseAll_AllWhenTrue_ElseNotQueries(bool predicate, int expectedHits)
    {
        return TestHost.RunTest(
            builder =>
            {
                builder.AddPipelineBehaviour(typeof(ProbePipelineBehaviour<,>))
                    .ExcludeQueries()
                    .Unless(_ => Task.FromResult(predicate))
                    .OtherwiseAll();
            },
            async (dispatcher, sink) =>
            {
                var hits = await dispatcher.DispatchAllAndGetPipelineHits(sink);
                Assert.Equal(expectedHits, hits.Length);
            });
    }

    [Theory]
    [InlineData(true, 2)]
    [InlineData(false, 4)]
    public Task ExcludeCommands_When_Sync_OtherwiseAll_NotCommandsWhenTrue_ElseAll(bool predicate, int expectedHits)
    {
        return TestHost.RunTest(
            builder =>
            {
                builder.AddPipelineBehaviour(typeof(ProbePipelineBehaviour<,>))
                    .ExcludeCommands()
                    .When(_ => predicate)
                    .OtherwiseAll();
            },
            async (dispatcher, sink) =>
            {
                var hits = await dispatcher.DispatchAllAndGetPipelineHits(sink);
                Assert.Equal(expectedHits, hits.Length);
            });
    }

    [Theory]
    [InlineData(true, 2)]
    [InlineData(false, 4)]
    public Task ExcludeCommands_When_Async_OtherwiseAll_NotCommandsWhenTrue_ElseAll(bool predicate, int expectedHits)
    {
        return TestHost.RunTest(
            builder =>
            {
                builder.AddPipelineBehaviour(typeof(ProbePipelineBehaviour<,>))
                    .ExcludeCommands()
                    .When(_ => Task.FromResult(predicate))
                    .OtherwiseAll();
            },
            async (dispatcher, sink) =>
            {
                var hits = await dispatcher.DispatchAllAndGetPipelineHits(sink);
                Assert.Equal(expectedHits, hits.Length);
            });
    }

    [Theory]
    [InlineData(true, 4)]
    [InlineData(false, 2)]
    public Task ExcludeCommands_Unless_Sync_OtherwiseAll_AllWhenTrue_ElseNotCommands(bool predicate, int expectedHits)
    {
        return TestHost.RunTest(
            builder =>
            {
                builder.AddPipelineBehaviour(typeof(ProbePipelineBehaviour<,>))
                    .ExcludeCommands()
                    .Unless(_ => predicate)
                    .OtherwiseAll();
            },
            async (dispatcher, sink) =>
            {
                var hits = await dispatcher.DispatchAllAndGetPipelineHits(sink);
                Assert.Equal(expectedHits, hits.Length);
            });
    }

    [Theory]
    [InlineData(true, 4)]
    [InlineData(false, 2)]
    public Task ExcludeCommands_Unless_Async_OtherwiseAll_AllWhenTrue_ElseNotCommands(bool predicate, int expectedHits)
    {
        return TestHost.RunTest(
            builder =>
            {
                builder.AddPipelineBehaviour(typeof(ProbePipelineBehaviour<,>))
                    .ExcludeCommands()
                    .Unless(_ => Task.FromResult(predicate))
                    .OtherwiseAll();
            },
            async (dispatcher, sink) =>
            {
                var hits = await dispatcher.DispatchAllAndGetPipelineHits(sink);
                Assert.Equal(expectedHits, hits.Length);
            });
    }

    // Plain gates with OtherwiseAll (ingen explicit urval ⇒ ALLA oavsett)
    [Theory]
    [InlineData(true, 4)]
    [InlineData(false, 4)]
    public Task When_Sync_OtherwiseAll_AlwaysAll(bool predicate, int expectedHits)
    {
        return TestHost.RunTest(
            builder =>
            {
                builder.AddPipelineBehaviour(typeof(ProbePipelineBehaviour<,>))
                    .When(_ => predicate)
                    .OtherwiseAll();
            },
            async (dispatcher, sink) =>
            {
                var hits = await dispatcher.DispatchAllAndGetPipelineHits(sink);
                Assert.Equal(expectedHits, hits.Length);
            });
    }

    [Theory]
    [InlineData(true, 4)]
    [InlineData(false, 4)]
    public Task Unless_Sync_OtherwiseAll_AlwaysAll(bool predicate, int expectedHits)
    {
        return TestHost.RunTest(
            builder =>
            {
                builder.AddPipelineBehaviour(typeof(ProbePipelineBehaviour<,>))
                    .Unless(_ => predicate)
                    .OtherwiseAll();
            },
            async (dispatcher, sink) =>
            {
                var hits = await dispatcher.DispatchAllAndGetPipelineHits(sink);
                Assert.Equal(expectedHits, hits.Length);
            });
    }

    // =====================================================================================
    // 3) ENABLEDWHEN (GATE) + WHEN/UNLESS
    // =====================================================================================

    [Theory]
    [InlineData(true, 4)]
    [InlineData(false, 0)]
    public Task EnabledWhen_Sync_Then_When_Sync_NoFallback_AllWhenTrue_OtherwiseNone(bool predicate, int expectedHits)
    {
        return TestHost.RunTest(
            builder =>
            {
                builder.AddPipelineBehaviour(typeof(ProbePipelineBehaviour<,>))
                    .EnabledWhen(_ => true)
                    .When(_ => predicate);
            },
            async (dispatcher, sink) =>
            {
                var hits = await dispatcher.DispatchAllAndGetPipelineHits(sink);
                Assert.Equal(expectedHits, hits.Length);
            });
    }

    [Theory]
    [InlineData(true, 4)]
    [InlineData(false, 0)]
    public Task EnabledWhen_Async_Then_When_Sync_NoFallback_AllWhenTrue_OtherwiseNone(bool predicate, int expectedHits)
    {
        return TestHost.RunTest(
            builder =>
            {
                builder.AddPipelineBehaviour(typeof(ProbePipelineBehaviour<,>))
                    .EnabledWhen(_ => Task.FromResult(true))
                    .When(_ => predicate);
            },
            async (dispatcher, sink) =>
            {
                var hits = await dispatcher.DispatchAllAndGetPipelineHits(sink);
                Assert.Equal(expectedHits, hits.Length);
            });
    }

    [Theory]
    [InlineData(true, 4)]
    [InlineData(false, 0)]
    public Task EnabledWhen_Sync_Then_When_Async_NoFallback_AllWhenTrue_OtherwiseNone(bool predicate, int expectedHits)
    {
        return TestHost.RunTest(
            builder =>
            {
                builder.AddPipelineBehaviour(typeof(ProbePipelineBehaviour<,>))
                    .EnabledWhen(_ => true)
                    .When(_ => Task.FromResult(predicate));
            },
            async (dispatcher, sink) =>
            {
                var hits = await dispatcher.DispatchAllAndGetPipelineHits(sink);
                Assert.Equal(expectedHits, hits.Length);
            });
    }

    [Theory]
    [InlineData(true, 4)]
    [InlineData(false, 0)]
    public Task EnabledWhen_Async_Then_When_Async_NoFallback_AllWhenTrue_OtherwiseNone(bool predicate, int expectedHits)
    {
        return TestHost.RunTest(
            builder =>
            {
                builder.AddPipelineBehaviour(typeof(ProbePipelineBehaviour<,>))
                    .EnabledWhen(_ => Task.FromResult(true))
                    .When(_ => Task.FromResult(predicate));
            },
            async (dispatcher, sink) =>
            {
                var hits = await dispatcher.DispatchAllAndGetPipelineHits(sink);
                Assert.Equal(expectedHits, hits.Length);
            });
    }

    [Theory]
    [InlineData(true, 0)]
    [InlineData(false, 4)]
    public Task EnabledWhen_Sync_Then_Unless_Sync_NoFallback_NoneWhenTrue_OtherwiseAll(bool predicate, int expectedHits)
    {
        return TestHost.RunTest(
            builder =>
            {
                builder.AddPipelineBehaviour(typeof(ProbePipelineBehaviour<,>))
                    .EnabledWhen(_ => true)
                    .Unless(_ => predicate);
            },
            async (dispatcher, sink) =>
            {
                var hits = await dispatcher.DispatchAllAndGetPipelineHits(sink);
                Assert.Equal(expectedHits, hits.Length);
            });
    }

    [Theory]
    [InlineData(true, 0)]
    [InlineData(false, 4)]
    public Task EnabledWhen_Async_Then_Unless_Sync_NoFallback_NoneWhenTrue_OtherwiseAll(bool predicate, int expectedHits)
    {
        return TestHost.RunTest(
            builder =>
            {
                builder.AddPipelineBehaviour(typeof(ProbePipelineBehaviour<,>))
                    .EnabledWhen(_ => Task.FromResult(true))
                    .Unless(_ => predicate);
            },
            async (dispatcher, sink) =>
            {
                var hits = await dispatcher.DispatchAllAndGetPipelineHits(sink);
                Assert.Equal(expectedHits, hits.Length);
            });
    }

    [Theory]
    [InlineData(true, 0)]
    [InlineData(false, 4)]
    public Task EnabledWhen_Sync_Then_Unless_Async_NoFallback_NoneWhenTrue_OtherwiseAll(bool predicate, int expectedHits)
    {
        return TestHost.RunTest(
            builder =>
            {
                builder.AddPipelineBehaviour(typeof(ProbePipelineBehaviour<,>))
                    .EnabledWhen(_ => true)
                    .Unless(_ => Task.FromResult(predicate));
            },
            async (dispatcher, sink) =>
            {
                var hits = await dispatcher.DispatchAllAndGetPipelineHits(sink);
                Assert.Equal(expectedHits, hits.Length);
            });
    }

    [Theory]
    [InlineData(true, 0)]
    [InlineData(false, 4)]
    public Task EnabledWhen_Async_Then_Unless_Async_NoFallback_NoneWhenTrue_OtherwiseAll(bool predicate, int expectedHits)
    {
        return TestHost.RunTest(
            builder =>
            {
                builder.AddPipelineBehaviour(typeof(ProbePipelineBehaviour<,>))
                    .EnabledWhen(_ => Task.FromResult(true))
                    .Unless(_ => Task.FromResult(predicate));
            },
            async (dispatcher, sink) =>
            {
                var hits = await dispatcher.DispatchAllAndGetPipelineHits(sink);
                Assert.Equal(expectedHits, hits.Length);
            });
    }

    // EnabledWhen + Exclude + When + OtherwiseAll
    [Theory]
    [InlineData(true, 2)]
    [InlineData(false, 4)]
    public Task EnabledWhen_True_Then_ExcludeCommands_When_Sync_OtherwiseAll_NotCommandsWhenTrue_ElseAll(bool predicate, int expectedHits)
    {
        return TestHost.RunTest(
            builder =>
            {
                builder.AddPipelineBehaviour(typeof(ProbePipelineBehaviour<,>))
                    .EnabledWhen(_ => true)
                    .ExcludeCommands()
                    .When(_ => predicate)
                    .OtherwiseAll();
            },
            async (dispatcher, sink) =>
            {
                var hits = await dispatcher.DispatchAllAndGetPipelineHits(sink);
                Assert.Equal(expectedHits, hits.Length);
            });
    }

    [Theory]
    [InlineData(true, 2)]
    [InlineData(false, 4)]
    public Task EnabledWhen_True_Async_Then_ExcludeCommands_When_Async_OtherwiseAll_NotCommandsWhenTrue_ElseAll(bool predicate, int expectedHits)
    {
        return TestHost.RunTest(
            builder =>
            {
                builder.AddPipelineBehaviour(typeof(ProbePipelineBehaviour<,>))
                    .EnabledWhen(_ => Task.FromResult(true))
                    .ExcludeCommands()
                    .When(_ => Task.FromResult(predicate))
                    .OtherwiseAll();
            },
            async (dispatcher, sink) =>
            {
                var hits = await dispatcher.DispatchAllAndGetPipelineHits(sink);
                Assert.Equal(expectedHits, hits.Length);
            });
    }

    // Gate=false suites (alla kombinationer i MemberData => aldrig träff)
    [Theory]
    [MemberData(nameof(TestDataProvider.PipelineBehaviourWhenUnlessRegistrationActions), MemberType = typeof(TestDataProvider))]
    public Task EnabledWhen_False_Sync_DisablesBehaviour_Completely<T>(Action<IPipelineBehaviourRules> chaining)
    {
        return TestHost.RunTest(
            builder =>
            {
                var reg = builder.AddPipelineBehaviour(typeof(ProbePipelineBehaviour<,>))
                    .EnabledWhen(_ => false);
                chaining(reg!);
            },
            async (dispatcher, sink) =>
            {
                var hits = await dispatcher.DispatchAllAndGetPipelineHits(sink);
                Assert.Empty(hits);
            });
    }

    [Theory]
    [MemberData(nameof(TestDataProvider.PipelineBehaviourWhenUnlessRegistrationActions), MemberType = typeof(TestDataProvider))]
    public Task EnabledWhen_False_Async_DisablesBehaviour_Completely<T>(Action<IPipelineBehaviourRules> chaining)
    {
        return TestHost.RunTest(
            builder =>
            {
                var reg = builder.AddPipelineBehaviour(typeof(ProbePipelineBehaviour<,>))
                    .EnabledWhen(_ => Task.FromResult(false));
                chaining(reg!);
            },
            async (dispatcher, sink) =>
            {
                var hits = await dispatcher.DispatchAllAndGetPipelineHits(sink);
                Assert.Empty(hits);
            });
    }

    // Gate exception => disable all
    [Theory]
    [MemberData(nameof(TestDataProvider.PipelineBehaviourWhenUnlessRegistrationActions), MemberType = typeof(TestDataProvider))]
    public Task EnabledWhen_Exception_Sync_DisablesBehaviour_Completely<T>(Action<IPipelineBehaviourRules> chaining)
    {
        return TestHost.RunTest(
            builder =>
            {
                var reg = builder.AddPipelineBehaviour(typeof(ProbePipelineBehaviour<,>))
                    .EnabledWhen(_ => TestHelpers.ThrowException());
                chaining(reg!);
            },
            async (dispatcher, sink) =>
            {
                var hits = await dispatcher.DispatchAllAndGetPipelineHits(sink);
                Assert.Empty(hits);
            });
    }

    [Theory]
    [MemberData(nameof(TestDataProvider.PipelineBehaviourWhenUnlessRegistrationActions), MemberType = typeof(TestDataProvider))]
    public Task EnabledWhen_Exception_Async_DisablesBehaviour_Completely<T>(Action<IPipelineBehaviourRules> chaining)
    {
        return TestHost.RunTest(
            builder =>
            {
                var reg = builder.AddPipelineBehaviour(typeof(ProbePipelineBehaviour<,>))
                    .EnabledWhen(_ => TestHelpers.ThrowExceptionAsync());
                chaining(reg!);
            },
            async (dispatcher, sink) =>
            {
                var hits = await dispatcher.DispatchAllAndGetPipelineHits(sink);
                Assert.Empty(hits);
            });
    }

    // =====================================================================================
    // 4) KOMBOS: Include/Exclude + When/Unless + OtherwiseAll (extra exempel)
    // =====================================================================================

    [Theory]
    [InlineData(true, 1)]
    [InlineData(false, 4)]
    public Task Include_SingleType_When_Sync_OtherwiseAll_IncludedWhenTrue_ElseAll(bool predicate, int expectedHits)
    {
        return TestHost.RunTest(
            builder =>
            {
                builder.AddPipelineBehaviour(typeof(ProbePipelineBehaviour<,>))
                    .Include<GetUserQuery>()
                    .When(_ => predicate)
                    .OtherwiseAll();
            },
            async (dispatcher, sink) =>
            {
                var hits = await dispatcher.DispatchAllAndGetPipelineHits(sink);
                Assert.Equal(expectedHits, hits.Length);
            });
    }

    [Theory]
    [InlineData(true, 1)]
    [InlineData(false, 4)]
    public Task Include_SingleType_When_Async_OtherwiseAll_IncludedWhenTrue_ElseAll(bool predicate, int expectedHits)
    {
        return TestHost.RunTest(
            builder =>
            {
                builder.AddPipelineBehaviour(typeof(ProbePipelineBehaviour<,>))
                    .Include<GetUserQuery>()
                    .When(_ => Task.FromResult(predicate))
                    .OtherwiseAll();
            },
            async (dispatcher, sink) =>
            {
                var hits = await dispatcher.DispatchAllAndGetPipelineHits(sink);
                Assert.Equal(expectedHits, hits.Length);
            });
    }

    [Theory]
    [InlineData(true, 4)]
    [InlineData(false, 1)]
    public Task Include_SingleType_Unless_Sync_OtherwiseAll_AllWhenTrue_ElseIncluded(bool predicate, int expectedHits)
    {
        return TestHost.RunTest(
            builder =>
            {
                builder.AddPipelineBehaviour(typeof(ProbePipelineBehaviour<,>))
                    .Include<GetUserQuery>()
                    .Unless(_ => predicate)
                    .OtherwiseAll();
            },
            async (dispatcher, sink) =>
            {
                var hits = await dispatcher.DispatchAllAndGetPipelineHits(sink);
                Assert.Equal(expectedHits, hits.Length);
            });
    }

    [Theory]
    [InlineData(true, 4)]
    [InlineData(false, 1)]
    public Task Include_SingleType_Unless_Async_OtherwiseAll_AllWhenTrue_ElseIncluded(bool predicate, int expectedHits)
    {
        return TestHost.RunTest(
            builder =>
            {
                builder.AddPipelineBehaviour(typeof(ProbePipelineBehaviour<,>))
                    .Include<GetUserQuery>()
                    .Unless(_ => Task.FromResult(predicate))
                    .OtherwiseAll();
            },
            async (dispatcher, sink) =>
            {
                var hits = await dispatcher.DispatchAllAndGetPipelineHits(sink);
                Assert.Equal(expectedHits, hits.Length);
            });
    }

    [Theory]
    [InlineData(true, 3)]
    [InlineData(false, 4)]
    public Task Exclude_SingleType_When_Sync_OtherwiseAll_NotExcludedWhenTrue_ElseAll(bool predicate, int expectedHits)
    {
        return TestHost.RunTest(
            builder =>
            {
                builder.AddPipelineBehaviour(typeof(ProbePipelineBehaviour<,>))
                    .Exclude<GetUserQuery>()
                    .When(_ => predicate)
                    .OtherwiseAll();
            },
            async (dispatcher, sink) =>
            {
                var hits = await dispatcher.DispatchAllAndGetPipelineHits(sink);
                Assert.Equal(expectedHits, hits.Length);
            });
    }

    [Theory]
    [InlineData(true, 3)]
    [InlineData(false, 4)]
    public Task Exclude_SingleType_When_Async_OtherwiseAll_NotExcludedWhenTrue_ElseAll(bool predicate, int expectedHits)
    {
        return TestHost.RunTest(
            builder =>
            {
                builder.AddPipelineBehaviour(typeof(ProbePipelineBehaviour<,>))
                    .Exclude<GetUserQuery>()
                    .When(_ => Task.FromResult(predicate))
                    .OtherwiseAll();
            },
            async (dispatcher, sink) =>
            {
                var hits = await dispatcher.DispatchAllAndGetPipelineHits(sink);
                Assert.Equal(expectedHits, hits.Length);
            });
    }

    // Advanced Unless (TYPE + OBJ + SP) — utan & med OtherwiseAll (rättade namn)
    [Theory]
    [InlineData(true, 0)]
    [InlineData(false, 3)]
    public Task Exclude_SingleType_Unless_Advanced_Sync_NoFallback_BlocksWhenTrue_ElseNotExcluded(bool predicate, int expectedHits)
    {
        return TestHost.RunTest(
            builder =>
            {
                builder.AddPipelineBehaviour(typeof(ProbePipelineBehaviour<,>))
                    .Exclude<GetUserQuery>()
                    .Unless((_, __, ___) => predicate);
            },
            async (dispatcher, sink) =>
            {
                var hits = await dispatcher.DispatchAllAndGetPipelineHits(sink);
                Assert.Equal(expectedHits, hits.Length);
            });
    }

    [Theory]
    [InlineData(true, 4)]
    [InlineData(false, 3)]
    public Task Exclude_SingleType_Unless_Advanced_Sync_OtherwiseAll_AllWhenTrue_ElseNotExcluded(bool predicate, int expectedHits)
    {
        return TestHost.RunTest(
            builder =>
            {
                builder.AddPipelineBehaviour(typeof(ProbePipelineBehaviour<,>))
                    .Exclude<GetUserQuery>()
                    .Unless((_, __, ___) => predicate)
                    .OtherwiseAll();
            },
            async (dispatcher, sink) =>
            {
                var hits = await dispatcher.DispatchAllAndGetPipelineHits(sink);
                Assert.Equal(expectedHits, hits.Length);
            });
    }

    [Theory]
    [InlineData(true, 4)]
    [InlineData(false, 3)]
    public Task Exclude_SingleType_Unless_Advanced_Async_OtherwiseAll_AllWhenTrue_ElseNotExcluded(bool predicate, int expectedHits)
    {
        return TestHost.RunTest(
            builder =>
            {
                builder.AddPipelineBehaviour(typeof(ProbePipelineBehaviour<,>))
                    .Exclude<GetUserQuery>()
                    .Unless((_, __, ___) => Task.FromResult(predicate))
                    .OtherwiseAll();
            },
            async (dispatcher, sink) =>
            {
                var hits = await dispatcher.DispatchAllAndGetPipelineHits(sink);
                Assert.Equal(expectedHits, hits.Length);
            });
    }

    // =====================================================================================
    // 5) EXCEPTION-POLICY (When = fail-closed, Unless = fail-open) + FALLBACK
    // =====================================================================================

    [Fact]
    public Task IncludeCommands_When_Exception_Sync_NoFallback_BlocksAll()
    {
        return TestHost.RunTest(
            builder =>
            {
                builder.AddPipelineBehaviour(typeof(ProbePipelineBehaviour<,>))
                    .IncludeCommands()
                    .When(_ => TestHelpers.ThrowException());
            },
            async (dispatcher, sink) =>
            {
                var hits = await dispatcher.DispatchAllAndGetPipelineHits(sink);
                Assert.Empty(hits);
            });
    }

    [Fact]
    public Task IncludeCommands_When_Exception_Sync_OtherwiseAll_FallsBackToAll()
    {
        return TestHost.RunTest(
            builder =>
            {
                builder.AddPipelineBehaviour(typeof(ProbePipelineBehaviour<,>))
                    .IncludeCommands()
                    .When(_ => TestHelpers.ThrowException())
                    .OtherwiseAll();
            },
            async (dispatcher, sink) =>
            {
                var hits = await dispatcher.DispatchAllAndGetPipelineHits(sink);
                Assert.Equal(4, hits.Length);
            });
    }

    // Nytt: IncludeQueries + When(exception) + OtherwiseAll => ALL
    [Fact]
    public Task IncludeQueries_When_Exception_Sync_OtherwiseAll_FallsBackToAll()
    {
        return TestHost.RunTest(
            builder =>
            {
                builder.AddPipelineBehaviour(typeof(ProbePipelineBehaviour<,>))
                    .IncludeQueries()
                    .When(_ => TestHelpers.ThrowException())
                    .OtherwiseAll();
            },
            async (dispatcher, sink) =>
            {
                var hits = await dispatcher.DispatchAllAndGetPipelineHits(sink);
                Assert.Equal(4, hits.Length);
            });
    }

    [Fact]
    public Task IncludeQueries_Unless_Exception_Sync_NoFallback_AppliesQueries()
    {
        return TestHost.RunTest(
            builder =>
            {
                builder.AddPipelineBehaviour(typeof(ProbePipelineBehaviour<,>))
                    .IncludeQueries()
                    .Unless(_ => TestHelpers.ThrowException());
            },
            async (dispatcher, sink) =>
            {
                var hits = await dispatcher.DispatchAllAndGetPipelineHits(sink);
                Assert.Single(hits);
            });
    }

    [Fact]
    public Task ExcludeQueries_When_Exception_Sync_OtherwiseAll_FallsBackToAll()
    {
        return TestHost.RunTest(
            builder =>
            {
                builder.AddPipelineBehaviour(typeof(ProbePipelineBehaviour<,>))
                    .ExcludeQueries()
                    .When(_ => TestHelpers.ThrowException())
                    .OtherwiseAll();
            },
            async (dispatcher, sink) =>
            {
                var hits = await dispatcher.DispatchAllAndGetPipelineHits(sink);
                Assert.Equal(4, hits.Length);
            });
    }

    // Nytt: ExcludeQueries + Unless(exception) ⇒ fail-open ⇒ urval kvar (3)
    [Fact]
    public Task ExcludeQueries_Unless_Exception_Sync_NoFallback_AppliesNotQueries()
    {
        return TestHost.RunTest(
            builder =>
            {
                builder.AddPipelineBehaviour(typeof(ProbePipelineBehaviour<,>))
                    .ExcludeQueries()
                    .Unless(_ => TestHelpers.ThrowException());
            },
            async (dispatcher, sink) =>
            {
                var hits = await dispatcher.DispatchAllAndGetPipelineHits(sink);
                Assert.Equal(3, hits.Length);
            });
    }

    [Fact]
    public Task ExcludeQueries_Unless_Exception_Async_NoFallback_AppliesNotQueries()
    {
        return TestHost.RunTest(
            builder =>
            {
                builder.AddPipelineBehaviour(typeof(ProbePipelineBehaviour<,>))
                    .ExcludeQueries()
                    .Unless(_ => TestHelpers.ThrowExceptionAsync());
            },
            async (dispatcher, sink) =>
            {
                var hits = await dispatcher.DispatchAllAndGetPipelineHits(sink);
                Assert.Equal(3, hits.Length);
            });
    }

    [Fact]
    public Task Advanced_When_Exception_Sync_OtherwiseAll_AllowsAll()
    {
        return TestHost.RunTest(
            builder =>
            {
                builder.AddPipelineBehaviour(typeof(ProbePipelineBehaviour<,>))
                    .IncludeQueries()
                    .When((t, obj, sp) => TestHelpers.ThrowException())
                    .OtherwiseAll();
            },
            async (dispatcher, sink) =>
            {
                var hits = await dispatcher.DispatchAllAndGetPipelineHits(sink);
                Assert.Equal(4, hits.Length);
            });
    }

    [Fact]
    public Task EnabledWhen_True_Then_When_Exception_Sync_NoFallback_RemainsBlocked()
    {
        return TestHost.RunTest(
            builder =>
            {
                builder.AddPipelineBehaviour(typeof(ProbePipelineBehaviour<,>))
                    .EnabledWhen(_ => true)
                    .IncludeQueries()
                    .When(_ => TestHelpers.ThrowException());
            },
            async (dispatcher, sink) =>
            {
                var hits = await dispatcher.DispatchAllAndGetPipelineHits(sink);
                Assert.Empty(hits);
            });
    }

    [Fact]
    public Task IncludeCommands_Unless_Exception_Async_OtherwiseAll_AppliesSelection_NoFallbackToAll()
    {
        // exception i Unless => fail-open => urval gäller (2); OtherwiseAll triggas inte
        return TestHost.RunTest(
            builder =>
            {
                builder.AddPipelineBehaviour(typeof(ProbePipelineBehaviour<,>))
                    .IncludeCommands()
                    .Unless(_ => TestHelpers.ThrowExceptionAsync())
                    .OtherwiseAll();
            },
            async (dispatcher, sink) =>
            {
                var hits = await dispatcher.DispatchAllAndGetPipelineHits(sink);
                Assert.Equal(2, hits.Length);
            });
    }

    [Fact]
    public Task Exclude_SingleType_When_Exception_Sync_NoFallback_BlocksAll()
    {
        return TestHost.RunTest(
            builder =>
            {
                builder.AddPipelineBehaviour(typeof(ProbePipelineBehaviour<,>))
                    .Exclude<GetUserQuery>()
                    .When(_ => TestHelpers.ThrowException());
            },
            async (dispatcher, sink) =>
            {
                var hits = await dispatcher.DispatchAllAndGetPipelineHits(sink);
                Assert.Empty(hits);
            });
    }

    // Exclude / Include två typer + exceptions + OtherwiseAll (oförändrade men döpta tydligare)
    [Fact]
    public Task Exclude_TwoTypes_When_Exception_Sync_NoFallback_BlocksAll()
    {
        return TestHost.RunTest(
            builder =>
            {
                builder.AddPipelineBehaviour(typeof(ProbePipelineBehaviour<,>))
                    .Exclude(typeof(GetUserQuery), typeof(CreateUserCommand))
                    .When(_ => TestHelpers.ThrowException());
            },
            async (dispatcher, sink) =>
            {
                var hits = await dispatcher.DispatchAllAndGetPipelineHits(sink);
                Assert.Empty(hits);
            });
    }

    [Fact]
    public Task Exclude_TwoTypes_Unless_Exception_Sync_NoFallback_AppliesSelectionTwo()
    {
        return TestHost.RunTest(
            builder =>
            {
                builder.AddPipelineBehaviour(typeof(ProbePipelineBehaviour<,>))
                    .Exclude(typeof(GetUserQuery), typeof(CreateUserCommand))
                    .Unless(_ => TestHelpers.ThrowException());
            },
            async (dispatcher, sink) =>
            {
                var hits = await dispatcher.DispatchAllAndGetPipelineHits(sink);
                Assert.Equal(2, hits.Length);
            });
    }

    [Fact]
    public Task Exclude_TwoTypes_When_Exception_Sync_OtherwiseAll_AllowsAll()
    {
        return TestHost.RunTest(
            builder =>
            {
                builder.AddPipelineBehaviour(typeof(ProbePipelineBehaviour<,>))
                    .Exclude(typeof(GetUserQuery), typeof(CreateUserCommand))
                    .When(_ => TestHelpers.ThrowException())
                    .OtherwiseAll();
            },
            async (dispatcher, sink) =>
            {
                var hits = await dispatcher.DispatchAllAndGetPipelineHits(sink);
                Assert.Equal(4, hits.Length);
            });
    }

    [Fact]
    public Task Exclude_TwoTypes_Unless_Exception_Sync_OtherwiseAll_AppliesSelectionTwo()
    {
        return TestHost.RunTest(
            builder =>
            {
                builder.AddPipelineBehaviour(typeof(ProbePipelineBehaviour<,>))
                    .Exclude(typeof(GetUserQuery), typeof(CreateUserCommand))
                    .Unless(_ => TestHelpers.ThrowException())
                    .OtherwiseAll();
            },
            async (dispatcher, sink) =>
            {
                var hits = await dispatcher.DispatchAllAndGetPipelineHits(sink);
                Assert.Equal(2, hits.Length);
            });
    }

    [Fact]
    public Task Include_SingleType_When_Exception_Sync_NoFallback_BlocksAll_FromSelection()
    {
        return TestHost.RunTest(
            builder =>
            {
                builder.AddPipelineBehaviour(typeof(ProbePipelineBehaviour<,>))
                    .Include<GetUserQuery>()
                    .When(_ => TestHelpers.ThrowException());
            },
            async (dispatcher, sink) =>
            {
                var hits = await dispatcher.DispatchAllAndGetPipelineHits(sink);
                Assert.Empty(hits);
            });
    }

    [Fact]
    public Task Include_SingleType_When_Exception_Sync_OtherwiseAll_AllowsAll()
    {
        return TestHost.RunTest(
            builder =>
            {
                builder.AddPipelineBehaviour(typeof(ProbePipelineBehaviour<,>))
                    .Include<GetUserQuery>()
                    .When(_ => TestHelpers.ThrowException())
                    .OtherwiseAll();
            },
            async (dispatcher, sink) =>
            {
                var hits = await dispatcher.DispatchAllAndGetPipelineHits(sink);
                Assert.Equal(4, hits.Length);
            });
    }

    [Fact]
    public Task Include_SingleType_Unless_Exception_Sync_NoFallback_AppliesSelectionOne()
    {
        return TestHost.RunTest(
            builder =>
            {
                builder.AddPipelineBehaviour(typeof(ProbePipelineBehaviour<,>))
                    .Include<GetUserQuery>()
                    .Unless(_ => TestHelpers.ThrowException());
            },
            async (dispatcher, sink) =>
            {
                var hits = await dispatcher.DispatchAllAndGetPipelineHits(sink);
                Assert.Single(hits);
            });
    }

    [Fact]
    public Task Include_TwoTypes_When_Exception_Sync_NoFallback_BlocksAll_FromSelection()
    {
        return TestHost.RunTest(
            builder =>
            {
                builder.AddPipelineBehaviour(typeof(ProbePipelineBehaviour<,>))
                    .Include(typeof(CreateUserCommand), typeof(GetUserQuery))
                    .When(_ => TestHelpers.ThrowException());
            },
            async (dispatcher, sink) =>
            {
                var hits = await dispatcher.DispatchAllAndGetPipelineHits(sink);
                Assert.Empty(hits);
            });
    }

    [Fact]
    public Task Include_TwoTypes_Unless_Exception_Sync_NoFallback_AppliesSelectionTwo()
    {
        return TestHost.RunTest(
            builder =>
            {
                builder.AddPipelineBehaviour(typeof(ProbePipelineBehaviour<,>))
                    .Include(typeof(CreateUserCommand), typeof(GetUserQuery))
                    .Unless(_ => TestHelpers.ThrowException());
            },
            async (dispatcher, sink) =>
            {
                var hits = await dispatcher.DispatchAllAndGetPipelineHits(sink);
                Assert.Equal(2, hits.Length);
            });
    }

    [Fact]
    public Task Include_TwoTypes_When_Exception_Sync_OtherwiseAll_AllowsAll()
    {
        return TestHost.RunTest(
            builder =>
            {
                builder.AddPipelineBehaviour(typeof(ProbePipelineBehaviour<,>))
                    .Include(typeof(CreateUserCommand), typeof(GetUserQuery))
                    .When(_ => TestHelpers.ThrowException())
                    .OtherwiseAll();
            },
            async (dispatcher, sink) =>
            {
                var hits = await dispatcher.DispatchAllAndGetPipelineHits(sink);
                Assert.Equal(4, hits.Length);
            });
    }

    [Fact]
    public Task Include_TwoTypes_Unless_Exception_Sync_OtherwiseAll_AppliesSelectionTwo()
    {
        return TestHost.RunTest(
            builder =>
            {
                builder.AddPipelineBehaviour(typeof(ProbePipelineBehaviour<,>))
                    .Include(typeof(CreateUserCommand), typeof(GetUserQuery))
                    .Unless(_ => TestHelpers.ThrowException())
                    .OtherwiseAll();
            },
            async (dispatcher, sink) =>
            {
                var hits = await dispatcher.DispatchAllAndGetPipelineHits(sink);
                Assert.Equal(2, hits.Length);
            });
    }

    // =====================================================================================
    // 6) REQUEST-GATES — TYPE-ONLY (Is) + OTHERWISEALL
    // =====================================================================================

    [Fact]
    public Task WhenRequestIs_TypeOnly_OtherwiseAll_AppliesAll()
    {
        return TestHost.RunTest(
            builder =>
            {
                builder.AddPipelineBehaviour(typeof(ProbePipelineBehaviour<,>))
                    .WhenRequestIs<GetUserQuery>()
                    .OtherwiseAll();
            },
            async (dispatcher, sink) =>
            {
                var hits = await dispatcher.DispatchAllAndGetPipelineHits(sink);
                Assert.Equal(4, hits.Length);
            });
    }

    [Fact]
    public Task UnlessRequestIs_TypeOnly_OtherwiseAll_AppliesAll()
    {
        return TestHost.RunTest(
            builder =>
            {
                builder.AddPipelineBehaviour(typeof(ProbePipelineBehaviour<,>))
                    .UnlessRequestIs<GetUserQuery>()
                    .OtherwiseAll();
            },
            async (dispatcher, sink) =>
            {
                var hits = await dispatcher.DispatchAllAndGetPipelineHits(sink);
                Assert.Equal(4, hits.Length);
            });
    }

    // =====================================================================================
    // 7) REQUEST-GATES — INSTANCE-PREDICATES + OTHERWISEALL (ordning: When, WhenAsync, Unless, UnlessAsync)
    // =====================================================================================

    [Theory]
    [InlineData(true, 4)]
    [InlineData(false, 4)]
    public Task WhenRequest_Sync_OtherwiseAll_AppliesAllRegardlessOfPredicate(bool cond, int expectedHits)
    {
        return TestHost.RunTest(
            builder =>
            {
                builder.AddPipelineBehaviour(typeof(ProbePipelineBehaviour<,>))
                    .WhenRequest<GetUserQuery>(_ => cond)
                    .OtherwiseAll();
            },
            async (dispatcher, sink) =>
            {
                var hits = await dispatcher.DispatchAllAndGetPipelineHits(sink);
                Assert.Equal(expectedHits, hits.Length);
            });
    }

    [Theory]
    [InlineData(true, 4)]
    [InlineData(false, 4)]
    public Task WhenRequest_Async_OtherwiseAll_AppliesAllRegardlessOfPredicate(bool cond, int expectedHits)
    {
        return TestHost.RunTest(
            builder =>
            {
                builder.AddPipelineBehaviour(typeof(ProbePipelineBehaviour<,>))
                    .WhenRequest<GetUserQuery>(_ => Task.FromResult(cond))
                    .OtherwiseAll();
            },
            async (dispatcher, sink) =>
            {
                var hits = await dispatcher.DispatchAllAndGetPipelineHits(sink);
                Assert.Equal(expectedHits, hits.Length);
            });
    }

    [Theory]
    [InlineData(true, 4)]
    [InlineData(false, 4)]
    public Task UnlessRequest_Sync_OtherwiseAll_AppliesAllRegardlessOfPredicate(bool cond, int expectedHits)
    {
        return TestHost.RunTest(
            builder =>
            {
                builder.AddPipelineBehaviour(typeof(ProbePipelineBehaviour<,>))
                    .UnlessRequest<GetUserQuery>(_ => cond)
                    .OtherwiseAll();
            },
            async (dispatcher, sink) =>
            {
                var hits = await dispatcher.DispatchAllAndGetPipelineHits(sink);
                Assert.Equal(expectedHits, hits.Length);
            });
    }

    [Theory]
    [InlineData(true, 4)]
    [InlineData(false, 4)]
    public Task UnlessRequest_Async_OtherwiseAll_AppliesAllRegardlessOfPredicate(bool cond, int expectedHits)
    {
        return TestHost.RunTest(
            builder =>
            {
                builder.AddPipelineBehaviour(typeof(ProbePipelineBehaviour<,>))
                    .UnlessRequest<GetUserQuery>(_ => Task.FromResult(cond))
                    .OtherwiseAll();
            },
            async (dispatcher, sink) =>
            {
                var hits = await dispatcher.DispatchAllAndGetPipelineHits(sink);
                Assert.Equal(expectedHits, hits.Length);
            });
    }

    // =====================================================================================
    // 8) REQUEST-GATES — EXCEPTION-POLICY + OTHERWISEALL
    // =====================================================================================

    [Fact]
    public Task WhenRequest_Exception_Sync_OtherwiseAll_FallsBackToAll()
    {
        // WhenRequest throw => fail-closed ⇒ ELSE (ALL)
        return TestHost.RunTest(
            builder =>
            {
                builder.AddPipelineBehaviour(typeof(ProbePipelineBehaviour<,>))
                    .WhenRequest<GetUserQuery>(_ => TestHelpers.ThrowException())
                    .OtherwiseAll();
            },
            async (dispatcher, sink) =>
            {
                var hits = await dispatcher.DispatchAllAndGetPipelineHits(sink);
                Assert.Equal(4, hits.Length);
            });
    }

    [Fact]
    public Task UnlessRequest_Exception_Sync_NoFallback_AppliesCurrentSelection_All()
    {
        // UnlessRequest throw => fail-open ⇒ ingen ELSE ⇒ utan urval ⇒ ALL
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
            });
    }

    [Fact]
    public Task UnlessRequest_Exception_Sync_OtherwiseAll_StillAppliesSelection_All()
    {
        return TestHost.RunTest(
            builder =>
            {
                builder.AddPipelineBehaviour(typeof(ProbePipelineBehaviour<,>))
                    .UnlessRequest<GetUserQuery>(_ => TestHelpers.ThrowException())
                    .OtherwiseAll();
            },
            async (dispatcher, sink) =>
            {
                var hits = await dispatcher.DispatchAllAndGetPipelineHits(sink);
                Assert.Equal(4, hits.Length);
            });
    }

    [Fact]
    public Task WhenRequest_Exception_Async_OtherwiseAll_FallsBackToAll()
    {
        return TestHost.RunTest(
            builder =>
            {
                builder.AddPipelineBehaviour(typeof(ProbePipelineBehaviour<,>))
                    .WhenRequest<GetUserQuery>(_ => TestHelpers.ThrowExceptionAsync())
                    .OtherwiseAll();
            },
            async (dispatcher, sink) =>
            {
                var hits = await dispatcher.DispatchAllAndGetPipelineHits(sink);
                Assert.Equal(4, hits.Length);
            });
    }

    [Fact]
    public Task UnlessRequest_Exception_Async_NoFallback_AppliesAll()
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
            });
    }

    // =====================================================================================
    // 9) ORDNING, DEDUP OCH ÖVRIGT
    // =====================================================================================

    [Fact]
    public Task BehaviourOrder_IsPreserved_ForThreeRegistrations()
    {
        return TestHost.RunTest(
            builder =>
            {
                builder.AddPipelineBehaviour(typeof(ProbePipelineBehaviour<,>));
                builder.AddPipelineBehaviour(typeof(Probe2PipelineBehaviour<,>));
                builder.AddPipelineBehaviour(typeof(Probe3PipelineBehaviour<,>));
            },
            async (dispatcher, sink) =>
            {
                await dispatcher.DispatchAsync(new GetUserQuery(1));

                var hits = sink.PipelineHits.ToArray();
                Assert.Equal(3, hits.Length);
                Assert.Equal("Probe:GetUserQuery", hits[0]);
                Assert.Equal("Probe2:GetUserQuery", hits[1]);
                Assert.Equal("Probe3:GetUserQuery", hits[2]);
            });
    }

    [Fact]
    public Task SameBehaviour_TwoPlain_WhenTrue_Sync_NoDoublePerRequest()
    {
        return TestHost.RunTest(
            builder =>
            {
                builder.AddPipelineBehaviour(typeof(ProbePipelineBehaviour<,>)).When(_ => true);
                builder.AddPipelineBehaviour(typeof(ProbePipelineBehaviour<,>)).When(_ => true);
            },
            async (dispatcher, sink) =>
            {
                var hits = await dispatcher.DispatchAllAndGetPipelineHits(sink);
                Assert.Equal(4, hits.Length);
            });
    }

    [Fact]
    public Task SameBehaviour_TwoPlain_WhenTrue_Async_NoDoublePerRequest()
    {
        return TestHost.RunTest(
            builder =>
            {
                builder.AddPipelineBehaviour(typeof(ProbePipelineBehaviour<,>)).When(_ => Task.FromResult(true));
                builder.AddPipelineBehaviour(typeof(ProbePipelineBehaviour<,>)).When(_ => Task.FromResult(true));
            },
            async (dispatcher, sink) =>
            {
                var hits = await dispatcher.DispatchAllAndGetPipelineHits(sink);
                Assert.Equal(4, hits.Length);
            });
    }

    [Fact]
    public Task SameSemanticBehaviour_Deduplicated_BySelectionAndGate()
    {
        return TestHost.RunTest(
            builder =>
            {
                builder.AddPipelineBehaviour(typeof(ProbePipelineBehaviour<,>))
                    .Include<GetUserQuery>()
                    .When(t => t == typeof(GetUserQuery));
            },
            async (dispatcher, sink) =>
            {
                var hits = await dispatcher.DispatchAllAndGetPipelineHits(sink);
                Assert.Single(hits);
            });
    }

    [Theory]
    [InlineData(true, 4)]
    [InlineData(false, 4)]
    public Task When_Advanced_Async_OtherwiseAll_AlwaysAll(bool pred, int expectedHits)
    {
        return TestHost.RunTest(
            builder =>
            {
                builder.AddPipelineBehaviour(typeof(ProbePipelineBehaviour<,>))
                    .When((t, obj, sp) => Task.FromResult(pred))
                    .OtherwiseAll();
            },
            async (dispatcher, sink) =>
            {
                var hits = await TestHelpers.DispatchAllAndGetPipelineHits(dispatcher, sink);
                Assert.Equal(expectedHits, hits.Length);
            });
    }

    [Fact]
    public Task TypeOnly_Gate_IsEvaluated_PerRequestType_NotPerInstance()
    {
        int evals = 0;

        return TestHost.RunTest(
            builder =>
            {
                builder.AddPipelineBehaviour(typeof(ProbePipelineBehaviour<,>))
                    .Include<GetUserQuery>()
                    .When(_ =>
                    {
                        evals++;
                        return true;
                    });
            },
            async (dispatcher, sink) =>
            {
                await dispatcher.DispatchAsync(new GetUserQuery(1));
                await dispatcher.DispatchAsync(new GetUserQuery(2));

                var hits = sink.PipelineHits.ToArray();
                Assert.Equal(2, hits.Length);
                Assert.Equal(1, evals);
            });
    }

    [Fact]
    public Task Mixed_AsyncGate_And_SyncRule_WorkTogether()
    {
        return TestHost.RunTest(
            builder =>
            {
                var reg = builder.AddPipelineBehaviour(typeof(ProbePipelineBehaviour<,>));
                reg.EnabledWhen((t, o, sp) => Task.FromResult(true)) // gate async
                   .WhenRequestIs<GetUserQuery>();                   // regel sync (type-only)
            },
            async (dispatcher, sink) =>
            {
                var hits = await TestHelpers.DispatchAllAndGetPipelineHits(dispatcher, sink);
                Assert.Single(hits);
                Assert.Contains(hits, h => h.StartsWith("Probe:GetUserQuery"));
            });
    }

    // =====================================================================================
    // 10) ENABLEDWHEN + INCLUDE/EXCLUDE + EXCEPTIONS + OTHERWISEALL (kombo-exempel)
    // =====================================================================================

    [Fact]
    public Task EnabledWhen_True_Then_ExcludeTwoTypes_When_Exception_Sync_OtherwiseAll_AllowsAll()
    {
        return TestHost.RunTest(
            builder =>
            {
                builder.AddPipelineBehaviour(typeof(ProbePipelineBehaviour<,>))
                       .EnabledWhen(_ => true)
                       .Exclude(typeof(GetUserQuery), typeof(CreateUserCommand))
                       .When(_ => TestHelpers.ThrowException())
                       .OtherwiseAll();
            },
            async (dispatcher, sink) =>
            {
                var hits = await dispatcher.DispatchAllAndGetPipelineHits(sink);
                Assert.Equal(4, hits.Length);
            });
    }


    [Fact]
    public Task EnabledWhen_True_Then_ExcludeTwoTypes_When_Exception_Async_OtherwiseAll_AllowsAll()
    {
        return TestHost.RunTest(
            builder =>
            {
                builder.AddPipelineBehaviour(typeof(ProbePipelineBehaviour<,>))
                    .EnabledWhen(_ => true)
                    .Exclude(typeof(GetUserQuery), typeof(CreateUserCommand))
                    .When(_ => TestHelpers.ThrowExceptionAsync())
                    .OtherwiseAll();
            },
            async (dispatcher, sink) =>
            {
                var hits = await dispatcher.DispatchAllAndGetPipelineHits(sink);
                Assert.Equal(4, hits.Length);
            });
    }

    [Fact]
    public Task EnabledWhen_True_Then_ExcludeSingleType_Unless_Exception_Sync_OtherwiseAll_AppliesSelection()
    {
        return TestHost.RunTest(
            builder =>
            {
                builder.AddPipelineBehaviour(typeof(ProbePipelineBehaviour<,>))
                    .EnabledWhen(_ => true)
                    .Exclude<GetUserQuery>()
                    .Unless(_ => TestHelpers.ThrowException())
                    .OtherwiseAll();
            },
            async (dispatcher, sink) =>
            {
                var hits = await dispatcher.DispatchAllAndGetPipelineHits(sink);
                Assert.Equal(3, hits.Length);
            });
    }

    [Fact]
    public Task EnabledWhen_True_Then_ExcludeSingleType_Unless_Exception_Async_OtherwiseAll_AppliesSelection()
    {
        return TestHost.RunTest(
            builder =>
            {
                builder.AddPipelineBehaviour(typeof(ProbePipelineBehaviour<,>))
                    .EnabledWhen(_ => true)
                    .Exclude<GetUserQuery>()
                    .Unless(_ => TestHelpers.ThrowExceptionAsync())
                    .OtherwiseAll();
            },
            async (dispatcher, sink) =>
            {
                var hits = await dispatcher.DispatchAllAndGetPipelineHits(sink);
                Assert.Equal(3, hits.Length);
            });
    }
}
