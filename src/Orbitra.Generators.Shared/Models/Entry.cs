using Microsoft.CodeAnalysis;

namespace Orbitra.Generators.Shared.Models;

internal sealed class Entry(INamedTypeSymbol request, ITypeSymbol result, INamedTypeSymbol handler, EntryKind kind)
{
    public INamedTypeSymbol Request = request;
    public ITypeSymbol Result = result;
    public INamedTypeSymbol Handler = handler;
    public EntryKind Kind = kind;
}
