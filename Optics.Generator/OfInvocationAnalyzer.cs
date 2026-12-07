using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

using static Macaron.Optics.Generator.DiagnosticDescriptors;
using static Macaron.Optics.Generator.OpticsKind;

namespace Macaron.Optics.Generator;

internal static class OfInvocationAnalyzer
{
    #region Methods
    public static bool IsCandidate(SyntaxNode syntaxNode)
    {
        if (syntaxNode is not InvocationExpressionSyntax { ArgumentList.Arguments.Count: 0 } invocationExpressionSyntax)
        {
            return false;
        }

        return invocationExpressionSyntax.Expression switch
        {
            GenericNameSyntax
            {
                Identifier.ValueText: "Of",
                TypeArgumentList.Arguments.Count: 1,
            } => true,
            MemberAccessExpressionSyntax
            {
                Name: GenericNameSyntax
                {
                    Identifier.ValueText: "Of",
                    TypeArgumentList.Arguments.Count: 1,
                },
            } => true,
            _ => false,
        };
    }

    public static AnalysisResult<TypeContext>? Analyze(
        GeneratorSyntaxContext generatorSyntaxContext,
        CancellationToken cancellationToken
    )
    {
        var expressionSyntax = (InvocationExpressionSyntax)generatorSyntaxContext.Node;
        var genericNameSyntax = GetGenericNameFromInvocation(expressionSyntax);
        var symbol = generatorSyntaxContext.SemanticModel.GetSymbolInfo(expressionSyntax, cancellationToken).Symbol;

        if (symbol is not IMethodSymbol
            {
                IsStatic: true,
                Name: "Of",
                Arity: 1,
                Parameters.Length: 0,
            } methodSymbol
        )
        {
            return null;
        }

        var typeArgumentList = genericNameSyntax.TypeArgumentList;

        if (typeArgumentList.Arguments is not [{ } typeArgument]
            || methodSymbol.TypeArguments is not [INamedTypeSymbol typeSymbol]
        )
        {
            return null;
        }

        const int lensOfType = 1;
        const int optionalOfType = 2;

        var type = methodSymbol.ContainingType is
            {
                Arity: 0,
                ContainingType: null,
                ContainingNamespace:
                {
                    Name: "Optics",
                    ContainingNamespace:
                    {
                        Name: "Macaron",
                        ContainingNamespace.IsGlobalNamespace: true,
                    },
                },
                Name: var containingTypeName,
            }
            ? containingTypeName switch
            {
                "Lens" => lensOfType,
                "Optional" => optionalOfType,
                _ => 0,
            }
            : 0;

        if (type == 0)
        {
            return null;
        }

        // Nullable한 형식은 지원하지 않는다.
        if (OpticsTargetValidation.IsNullable(typeSymbol))
        {
            return new AnalysisResult<TypeContext>.Failure(Diagnostic.Create(
                descriptor: OpticsTargetTypeCannotBeNullableRule,
                location: typeArgument.GetLocation(),
                messageArgs: [typeArgument]
            ));
        }

        // with 문을 지원하는 형식만 사용한다.
        if (!OpticsTargetValidation.SupportsWithExpression(typeSymbol))
        {
            return new AnalysisResult<TypeContext>.Failure(Diagnostic.Create(
                descriptor: OpticsTargetTypeMustSupportWithExpressionRule,
                location: typeArgument.GetLocation(),
                messageArgs: [typeArgument]
            ));
        }

        // 생성된 확장 클래스는 대상 타입 바깥에서 멤버를 조회한다.
        var lookupScope = new MemberLookupScope(generatorSyntaxContext.SemanticModel, Position: 0);

        var typeContext = type switch
        {
            lensOfType => new TypeContext(Kind: Lens, Symbol: typeSymbol, LookupScope: lookupScope),
            optionalOfType => new TypeContext(Kind: Optional, Symbol: typeSymbol, LookupScope: lookupScope),
            _ => throw new InvalidOperationException($"Invalid type: {type}"),
        };

        return new AnalysisResult<TypeContext>.Success(typeContext);

        #region Local Functions
        static GenericNameSyntax GetGenericNameFromInvocation(
            InvocationExpressionSyntax invocationExpressionSyntax
        )
        {
            return invocationExpressionSyntax.Expression switch
            {
                MemberAccessExpressionSyntax { Name: GenericNameSyntax genericName } => genericName,
                GenericNameSyntax genericName => genericName,
                _ => throw new InvalidOperationException("Invocation is not a valid Of<T>() candidate"),
            };
        }
        #endregion
    }
    #endregion
}
