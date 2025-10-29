using FluentValidation;
using Orbitra.Abstractions.Dispatching;
using Orbitra.Core;
using Orbitra.Core.Pipelines.Builders.Extensions;
using Orbitra.DependencyInjection.Microsoft.Generated;
using Orbitra.MinimalApiSample.Commands;
using Orbitra.MinimalApiSample.PipelineBehaviours;
using Orbitra.MinimalApiSample.Querys;
using Orbitra.MinimalApiSample.Validators;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddScoped<IValidator<CreateUserCommand>, CreateUserCommandValidator>();
builder.Services.AddDispatcher()
    .AddHandlers()
    .AddPipelineBehaviour(typeof(WritelinePipelineBehaviour<,>))
        .Unless(_ => IsProduction())
    .AddPipelineBehaviour(typeof(ValidationPipelineBehaviour<,>), TypeLifetime.Transient)
        .WhenRequest<CreateUserCommand>(static req => req.Validate);

var app = builder.Build();

app.MapGet("/user/{id}", (int id, IDispatcher dispatcher, CancellationToken token) =>
    dispatcher.DispatchAsync(new GetUserQuery(id), token));

app.MapPost("/user", (CreateUserCommand command, IDispatcher dispatcher, CancellationToken token) =>
    dispatcher.DispatchAsync(command, token));

app.MapGet("/health", async (IDispatcher dispatcher, CancellationToken token) =>
{
    var result = await dispatcher.DispatchAsync(new GetServiceHealthQuery(), token);
    return $"Server status: {result.Status}";
});

app.Run();

static Task<bool> IsProduction()
    => Task.FromResult(false);
