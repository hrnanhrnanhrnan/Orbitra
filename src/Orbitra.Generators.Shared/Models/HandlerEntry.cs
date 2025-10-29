using Microsoft.CodeAnalysis;

namespace Orbitra.Generators.Shared.Models;

internal sealed class HandlerEntry(INamedTypeSymbol request, ITypeSymbol result, INamedTypeSymbol handler, bool isCommand, string? lifetime)
{
    public INamedTypeSymbol Request = request;
    public ITypeSymbol Result = result;
    public INamedTypeSymbol Handler = handler;
    public bool IsCommand = isCommand;
    public string? Lifetime = lifetime;
}
