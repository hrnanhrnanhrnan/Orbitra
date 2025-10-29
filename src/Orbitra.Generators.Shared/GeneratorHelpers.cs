using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Orbitra.Generators.Shared;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Text;

namespace Orbitra.Generators;

internal static class GeneratorHelpers
{
    internal static void RegisterOutput<T>(this SourceProductionContext spc, T? model, string outputName, Func<T, string> render)
    {
        if (model is null)
        {
            return;
        }

        spc.AddSource(outputName, SourceText.From(render(model), Encoding.UTF8));
    }

    internal static string? GetHandlerLifetime(INamedTypeSymbol handlerType, INamedTypeSymbol? attributeLifetimeSymbol)
    {
        var lifetimeAttribute = handlerType
            .GetAttributes()
            .FirstOrDefault(a => SymbolEqualityComparer.Default.Equals(a.AttributeClass, attributeLifetimeSymbol));

        if (lifetimeAttribute is not { ConstructorArguments.Length: 1 })
        {
            return null;
        }

        var arg = lifetimeAttribute.ConstructorArguments[0];
        var lifetimeInt = (int)arg.Value!;
        return lifetimeInt switch
        {
            0 => $"global::{NamespaceConstants.Core}.TypeLifetime.Singleton",
            1 => $"global::{NamespaceConstants.Core}.TypeLifetime.Scoped",
            2 => $"global::{NamespaceConstants.Core}.TypeLifetime.Transient",
            _ => $"global::{NamespaceConstants.Core}.TypeLifetime.Transient"
        };
    }


    internal static string Fqn(ITypeSymbol t)
        => t.SpecialType switch
        {
            SpecialType.System_String => "string",
            SpecialType.System_Boolean => "bool",
            SpecialType.System_Char => "char",
            SpecialType.System_Object => "object",
            SpecialType.System_Void => "void",

            SpecialType.System_SByte => "sbyte",
            SpecialType.System_Byte => "byte",
            SpecialType.System_Int16 => "short",
            SpecialType.System_UInt16 => "ushort",
            SpecialType.System_Int32 => "int",
            SpecialType.System_UInt32 => "uint",
            SpecialType.System_Int64 => "long",
            SpecialType.System_UInt64 => "ulong",

            SpecialType.System_Decimal => "decimal",
            SpecialType.System_Single => "float",
            SpecialType.System_Double => "double",

            _ => GetCorrectStandardFqn(t)
        };

    internal static string GetCorrectStandardFqn(ITypeSymbol t)
    {
        var s = t.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
        return s.StartsWith("global::", StringComparison.Ordinal) ? s : "global::" + s;
    }

    internal static string FlatName(ITypeSymbol t)
    {
        var name = t.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);

        var sb = new StringBuilder(name.Length);
        foreach (var ch in name)
        {
            if (char.IsLetterOrDigit(ch) || ch == '_')
            {
                sb.Append(ch);
            }
            else
            {
                sb.Append('_');
            }
        }

        return sb.ToString();
    }

    internal static INamedTypeSymbol? FindMatchingHandler(
        Compilation c,
        INamedTypeSymbol handlerDef,
        INamedTypeSymbol reqType,
        ITypeSymbol resultType)
    {
        static IEnumerable<INamedTypeSymbol> AllTypes(INamespaceSymbol ns)
        {
            foreach (var m in ns.GetMembers())
            {
                if (m is INamespaceSymbol child)
                {
                    foreach (var t in AllTypes(child))
                    {
                        yield return t;
                    }
                }
                else if (m is INamedTypeSymbol t)
                {
                    yield return t;
                }
            }
        }

        var roots = new List<INamespaceSymbol> { c.Assembly.GlobalNamespace };
        roots.AddRange(c.SourceModule.ReferencedAssemblySymbols.Select(a => a.GlobalNamespace));

        return roots
            .SelectMany(AllTypes)
            .FirstOrDefault(t =>
                t.AllInterfaces.Any(ii =>
                    ii.OriginalDefinition.Equals(handlerDef, SymbolEqualityComparer.Default) &&
                    SymbolEqualityComparer.Default.Equals(ii.TypeArguments[0], reqType) &&
                    SymbolEqualityComparer.Default.Equals(ii.TypeArguments[1], resultType)));
    }

    internal static bool ImplementsInterface(INamedTypeSymbol request, INamedTypeSymbol? interfaceType)
        => interfaceType is not null && request.AllInterfaces.Any(ii => ii.OriginalDefinition.Equals(interfaceType, SymbolEqualityComparer.Default));

    internal static IEnumerable<INamedTypeSymbol> GetAllNamedTypes(INamespaceSymbol ns)
    {
        foreach (var m in ns.GetMembers())
        {
            if (m is INamespaceSymbol childNs)
            {
                foreach (var t in GetAllNamedTypes(childNs))
                {
                    yield return t;
                }
            }

            else if (m is INamedTypeSymbol t)
            {
                yield return t;
                foreach (var n in t.GetTypeMembers())
                {
                    yield return n;
                }
            }
        }
    }
}
