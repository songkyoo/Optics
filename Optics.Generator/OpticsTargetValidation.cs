using Microsoft.CodeAnalysis;

namespace Macaron.Optics.Generator;

internal static class OpticsTargetValidation
{
    public static bool IsNullable(INamedTypeSymbol typeSymbol)
    {
        return typeSymbol.NullableAnnotation == NullableAnnotation.Annotated
            || typeSymbol.OriginalDefinition.SpecialType == SpecialType.System_Nullable_T;
    }

    public static bool SupportsWithExpression(INamedTypeSymbol typeSymbol)
    {
        return typeSymbol.IsRecord || typeSymbol.TypeKind == TypeKind.Struct;
    }
}
