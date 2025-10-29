using Microsoft.Extensions.DependencyInjection;
using Orbitra.Abstractions.Dispatching;
using Orbitra.DependencyInjection.Microsoft.Generated;
using Orbitra.Core.Pipelines.Abstractions;

namespace Orbitra.Tests.Setup;

internal static class TestHost
{
    private static TestHostScope Build(
        Action<IDispatcherConfigurator>? configure = default)
    {
        var services = new ServiceCollection();
        var sink = new TestSink();

        var builder = services.AddDispatcher()
            .AddHandlers();

        services.AddSingleton(sink);

        configure?.Invoke(builder);
        var sp = services.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true });

        return new(sp.CreateScope(), sink);
    }

    public static Task RunTest(Action<IDispatcherConfigurator>? configure, Func<IDispatcher, TestSink, Task> testFunc)
    {
        using var testScope = Build(configure);
        var (sp, sink) = testScope;
        var dispatcher = sp.ServiceProvider.GetRequiredService<IDispatcher>();

        return testFunc(dispatcher, sink);
    }

    public static Task RunTest(Func<IDispatcher, TestSink, Task> testFunc)
        => RunTest(null, testFunc);
}
