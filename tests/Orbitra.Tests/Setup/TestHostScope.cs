using Microsoft.Extensions.DependencyInjection;

namespace Orbitra.Tests.Setup;

internal sealed record TestHostScope(IServiceScope Scope, TestSink Sink) : IDisposable
{
    public IServiceProvider Services => Scope.ServiceProvider;
    public TestSink Sink { get; } = Sink;
    public void Dispose() => Scope.Dispose();
}
