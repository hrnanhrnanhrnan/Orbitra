namespace Orbitra.MinimalApiSample.Models;

internal sealed record ServiceHealthModel(ServiceHealthStatus Status);

internal enum ServiceHealthStatus
{
    Good,
    Bad
}
