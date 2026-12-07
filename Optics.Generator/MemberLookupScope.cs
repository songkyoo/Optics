using Microsoft.CodeAnalysis;

namespace Macaron.Optics.Generator;

internal readonly record struct MemberLookupScope(SemanticModel SemanticModel, int Position)
{
    public bool ResolvesTo(ISymbol member, INamedTypeSymbol targetType, CancellationToken cancellationToken)
    {
        var candidates = SemanticModel.LookupSymbols(Position, targetType, member.Name);

        foreach (var candidate in candidates)
        {
            if (SymbolEqualityComparer.Default.Equals(candidate, member))
            {
                return true;
            }

            // 재정의된 프로퍼티가 기반 선언의 setter를 상속할 수 있다.
            for (
                var overridden = (candidate as IPropertySymbol)?.OverriddenProperty;
                overridden is not null;
                overridden = overridden.OverriddenProperty
            )
            {
                cancellationToken.ThrowIfCancellationRequested();

                if (SymbolEqualityComparer.Default.Equals(overridden, member))
                {
                    return true;
                }
            }
        }

        return false;
    }
}
