using System.Text;
using Microsoft.CodeAnalysis;

using static Microsoft.CodeAnalysis.SymbolDisplayFormat;

namespace Macaron.Optics.Generator;

internal static class HintNameFactory
{
    public static string Create(INamedTypeSymbol typeSymbol)
    {
        return Create(
            typeSymbol.Name,
            typeSymbol.Arity,
            typeSymbol.ToDisplayString(FullyQualifiedFormat),
            typeSymbol.ContainingAssembly?.ToString()
        );
    }

    public static string Create(string name, int arity, string fullyQualifiedName, string? assemblyIdentity)
    {
        var identity = string.IsNullOrWhiteSpace(assemblyIdentity)
            ? fullyQualifiedName
            : $"{assemblyIdentity}, {fullyQualifiedName}";

        const uint fnvPrime = 16777619;
        const uint offsetBasis = 2166136261;

        var hash = offsetBasis;

        foreach (var value in Encoding.UTF8.GetBytes(identity))
        {
            hash = unchecked((hash ^ value) * fnvPrime);
        }

        return $"{name}_{arity}.{hash:x8}.g.cs";
    }
}
