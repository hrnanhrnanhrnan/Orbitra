using FluentValidation;
using Orbitra.Abstractions.Pipelines;
using Orbitra.Abstractions.Requests;

namespace Orbitra.MinimalApiSample.PipelineBehaviours;

internal sealed class ValidationPipelineBehaviour<TRequest, TResult>(IEnumerable<IValidator<TRequest>> validators)
    : IPipelineBehaviour<TRequest, TResult>
        where TRequest : IRequest<TResult>
{
    public async Task<TResult> HandleAsync(TRequest request, DispatchHandlerDelegate<TResult> next, CancellationToken token = default)
    {
        Console.WriteLine($"Validating request {request?.GetType()?.Name ?? "Unknown request"}");
        if (!validators.Any())
        {
            return await next();
        }

        var results = await Task.WhenAll(validators.Select(x => x.ValidateAsync(request!, token)));
        var failures = results.SelectMany(x => x.Errors)
            .Where(e => e is not null)
            .ToArray();

        if (failures.Length > 0)
        {
            throw new ValidationException(failures);
        }

        return await next();
    }
}
