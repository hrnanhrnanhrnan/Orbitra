using System.Collections.Concurrent;
using Orbitra.Abstractions.Pipelines;
using Orbitra.Abstractions.Requests;
using Orbitra.Core;
using Orbitra.Core.Pipelines;
using Orbitra.Core.Pipelines.Abstractions;
using Orbitra.Core.Pipelines.Builders;
using Orbitra.Core.Pipelines.Builders.Extensions;
using Orbitra.Generated;

var sp = new ServiceContainer();
sp.AddHandler(new GetHealthRequestHandler());
var registry = new PipelineBehaviourRegistry();
var _ = new DispatcherConfigurator(sp, registry)
    .AddPipelineBehaviour(typeof(WritelinePipelineBehaviour<,>))
    .WhenRequest<GetHealthRequest>(static req => req.LogRequest);

var dispatcher = new Dispatcher(sp, registry);

var input = "";
while (true)
{
    Console.Write("Run pipeline (type exit to close): ");
    input = Console.ReadLine();
    if (input.IsExitCommand())
    {
        break;
    }

    var result = await dispatcher.DispatchAsync(new GetHealthRequest(input.IsYes()));
    Console.WriteLine($"Health status: {result.Status}");
}

internal static class StringExtensions
{
    public static bool IsExitCommand(this string? input)
        => input.EqualsIgnoreCase("Exit");

    public static bool IsYes(this string? input)
        => input.EqualsIgnoreCase("Yes");

    private static bool EqualsIgnoreCase(this string? input, string compareTo)
        => input?.Equals(compareTo, StringComparison.InvariantCultureIgnoreCase) ?? false;
}

internal sealed class WritelinePipelineBehaviour<TRequest, TResult> : IPipelineBehaviour<TRequest, TResult>
    where TRequest : IRequest<TResult>
{
    public Task<TResult> HandleAsync(TRequest request, DispatchHandlerDelegate<TResult> next, CancellationToken token = default)
    {
        Console.WriteLine($"Pipeline {GetType().Name} triggered by request {request?.GetType()?.Name ?? "Unknown request"}");
        return next();
    }
};

internal sealed class ServiceContainer : IServiceProvider, IServiceRegistrator
{
    private readonly ConcurrentDictionary<Type, object> singletons = [];
    private readonly List<Type> _behaviourFamilies = [];

    public void AddOpenGeneric(Type serviceOpenGeneric, Type implementation, TypeLifetime lifetime)
    {
        if (!implementation.IsGenericTypeDefinition)
        {
            throw new InvalidOperationException("");
        }

        _behaviourFamilies.Add(implementation);
    }

    public void AddHandler<TReq, TRes>(IRequestHandler<TReq, TRes> handler)
        where TReq : IRequest<TRes>
    {
        singletons[typeof(IRequestHandler<TReq, TRes>)] = handler;
    }

    public object? GetService(Type serviceType)
    {
        // Handle IEnumerable<...>
        if (serviceType.IsGenericType && serviceType.GetGenericTypeDefinition() == typeof(IEnumerable<>))
        {
            var elem = serviceType.GetGenericArguments()[0];

            if (elem.IsGenericType && elem.GetGenericTypeDefinition() == typeof(IPipelineBehaviour<,>))
            {
                var genericArgs = elem.GetGenericArguments(); // [TReq, TRes]

                // Create array of correct type
                var resultArray = Array.CreateInstance(elem, _behaviourFamilies.Count);

                for (int i = 0; i < _behaviourFamilies.Count; i++)
                {
                    var openGeneric = _behaviourFamilies[i];                 // t.ex. WritelinePipelineBehaviour<,>
                    var closed = openGeneric.MakeGenericType(genericArgs);   // WritelinePipelineBehaviour<TReq, TRes>

                    var instance = Activator.CreateInstance(closed)
                        ?? throw new InvalidOperationException($"Could not create instance of {closed.FullName}.");

                    resultArray.SetValue(instance, i);
                }

                return resultArray;
            }
        }

        // Handlers
        return singletons.TryGetValue(serviceType, out var existing)
            ? existing
            : null;
    }
}

internal enum Status { Good }
internal sealed record Health(Status Status);
internal sealed record GetHealthRequest(bool LogRequest) : IRequest<Health>;
internal sealed class GetHealthRequestHandler : IRequestHandler<GetHealthRequest, Health>
{
    public Task<Health> HandleAsync(GetHealthRequest request, CancellationToken token)
        => Task.FromResult(new Health(Status: Status.Good));
}
