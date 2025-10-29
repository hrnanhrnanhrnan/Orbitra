using Orbitra.Core.Pipelines.Abstractions;
using Orbitra.Core.Pipelines.Builders.Extensions;
using Orbitra.Tests.Requests;

namespace Orbitra.Tests;

internal static class TestDataProvider
{
    public static TheoryData<Action<IPipelineBehaviourRules>> PipelineBehaviourWhenUnlessRegistrationActions { get; } =
    [
        b => b.Include<GetUserQuery>(),
        b => b.Exclude<GetUserQuery>(),
        b => b.IncludeCommands(),
        b => b.IncludeQueries(),
        b => b.ExcludeCommands(),
        b => b.ExcludeQueries(),
        b => b.When(_ => true),
        b => b.When(_ => false),
        b => b.Unless(_ => true),
        b => b.Unless(_ => false),
        b => b.Include<GetUserQuery>().When(_ => false).OtherwiseAll(),
        b => b.Include<GetUserQuery>().When(_ => TestHelpers.ThrowExceptionAsync()).OtherwiseAll(),
        b => b.Include<GetUserQuery>().Unless(_ => false).OtherwiseAll(),
        b => b.Include<GetUserQuery>().Unless(_ => true).OtherwiseAll(),
        b => b.Include<GetUserQuery>().Unless(_ => TestHelpers.ThrowException()).OtherwiseAll(),
        b => b.WhenRequestIs<GetUserQuery>(),
        b => b.WhenRequest<GetUserQuery>(_ => true),
        b => b.WhenRequest<GetUserQuery>((_, __) => true),
        b => b.WhenRequest<GetUserQuery>(_ => TestHelpers.ThrowExceptionAsync()).OtherwiseAll(),
        b => b.UnlessRequestIs<GetUserQuery>(),
        b => b.UnlessRequest<GetUserQuery>(_ => TestHelpers.ThrowException()),
        b => b.UnlessRequest<GetUserQuery>((_, __) => true),
        b => b.UnlessRequest<GetUserQuery>(_ => true).OtherwiseAll(),
    ];
}
