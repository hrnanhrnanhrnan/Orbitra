using System.Collections.Generic;
using Microsoft.CodeAnalysis;

namespace Orbitra.Generators.Shared.Comparers;

internal sealed class TripComparer : IEqualityComparer<(INamedTypeSymbol req, ITypeSymbol res, INamedTypeSymbol handler)>
{
    public bool Equals((INamedTypeSymbol req, ITypeSymbol res, INamedTypeSymbol handler) x,
                       (INamedTypeSymbol req, ITypeSymbol res, INamedTypeSymbol handler) y) =>
        SymbolEqualityComparer.Default.Equals(x.req, y.req) &&
        SymbolEqualityComparer.Default.Equals(x.res, y.res) &&
        SymbolEqualityComparer.Default.Equals(x.handler, y.handler);

    public int GetHashCode((INamedTypeSymbol req, ITypeSymbol res, INamedTypeSymbol handler) obj)
    {
        unchecked
        {
            int h = 17;
            h = (h * 31) + SymbolEqualityComparer.Default.GetHashCode(obj.req);
            h = (h * 31) + SymbolEqualityComparer.Default.GetHashCode(obj.res);
            h = (h * 31) + SymbolEqualityComparer.Default.GetHashCode(obj.handler);
            return h;
        }
    }
}
