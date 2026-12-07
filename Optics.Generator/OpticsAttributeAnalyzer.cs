using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

using static Macaron.Optics.Generator.DiagnosticDescriptors;
using static Macaron.Optics.Generator.OpticsKind;

namespace Macaron.Optics.Generator;

internal static class OpticsAttributeAnalyzer
{
    #region Methods
    public static bool IsCandidate(SyntaxNode syntaxNode)
    {
        return syntaxNode is ClassDeclarationSyntax;
    }

    public static AnalysisResult<AttributeContext>? Analyze(
        GeneratorAttributeSyntaxContext context,
        OpticsKind kind,
        CancellationToken cancellationToken
    )
    {
        if (context.Attributes.Length != 1)
        {
            return null;
        }

        if (context.TargetNode is not ClassDeclarationSyntax declaration
            || context.TargetSymbol is not INamedTypeSymbol containingTypeSymbol)
        {
            return null;
        }

        var attribute = context.Attributes[0];
        var location = attribute.ApplicationSyntaxReference?
            .GetSyntax(cancellationToken)
            .GetLocation();

        if (!containingTypeSymbol.IsStatic)
        {
            return new AnalysisResult<AttributeContext>.Failure(Diagnostic.Create(
                descriptor: OpticsAttributeMustBeOnStaticClassRule,
                location,
                messageArgs: [containingTypeSymbol]
            ));
        }

        if (attribute.ConstructorArguments is [{ Value: IErrorTypeSymbol }])
        {
            return null;
        }

        var typeSymbol = attribute.ConstructorArguments is [{ Value: INamedTypeSymbol symbolArgument }]
            ? symbolArgument
            : containingTypeSymbol.ContainingType;

        if (typeSymbol is null)
        {
            return new AnalysisResult<AttributeContext>.Failure(Diagnostic.Create(
                descriptor: OpticsAttributeTargetMustBeSpecifiedRule,
                location,
                messageArgs: [containingTypeSymbol]
            ));
        }

        if (OpticsTargetValidation.IsNullable(typeSymbol))
        {
            return new AnalysisResult<AttributeContext>.Failure(Diagnostic.Create(
                descriptor: OpticsTargetTypeCannotBeNullableRule,
                location,
                messageArgs: [typeSymbol]
            ));
        }

        if (!OpticsTargetValidation.SupportsWithExpression(typeSymbol))
        {
            return new AnalysisResult<AttributeContext>.Failure(Diagnostic.Create(
                descriptor: OpticsAttributeTargetMustSupportWithExpressionRule,
                location,
                messageArgs: [typeSymbol]
            ));
        }

        // 생성된 멤버는 특성 클래스가 중첩된 위치에서 대상 타입의 멤버를 조회한다.
        var lookupScope = new MemberLookupScope(context.SemanticModel, declaration.Identifier.SpanStart);

        var attributeContext = kind switch
        {
            Lens => (AttributeContext)new LensOfAttributeContext(
                ContainingTypeSymbol: containingTypeSymbol,
                TypeSymbol: typeSymbol,
                LookupScope: lookupScope
            ),
            Optional => new OptionalOfAttributeContext(
                ContainingTypeSymbol: containingTypeSymbol,
                TypeSymbol: typeSymbol,
                LookupScope: lookupScope
            ),
            _ => throw new InvalidOperationException($"Invalid optics kind: {kind}"),
        };

        return new AnalysisResult<AttributeContext>.Success(attributeContext);
    }
    #endregion
}
