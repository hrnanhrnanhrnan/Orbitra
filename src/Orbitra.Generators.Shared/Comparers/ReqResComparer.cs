using System.Collections.Generic;
using Microsoft.CodeAnalysis;

namespace Orbitra.Generators.Shared.Comparers;

internal sealed class ReqResComparer : IEqualityComparer<(INamedTypeSymbol req, ITypeSymbol res)>
{
    public bool Equals((INamedTypeSymbol req, ITypeSymbol res) x, (INamedTypeSymbol req, ITypeSymbol res) y) =>
        SymbolEqualityComparer.Default.Equals(x.req, y.req) &&
        SymbolEqualityComparer.Default.Equals(x.res, y.res);

    public int GetHashCode((INamedTypeSymbol req, ITypeSymbol res) obj)
    {
        unchecked
        {
            int h = 17;
            h = (h * 31) + SymbolEqualityComparer.Default.GetHashCode(obj.req);
            h = (h * 31) + SymbolEqualityComparer.Default.GetHashCode(obj.res);
            return h;
        }
    }
}
