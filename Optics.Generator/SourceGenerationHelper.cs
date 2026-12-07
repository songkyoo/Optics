using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

using static Microsoft.CodeAnalysis.CSharp.SyntaxFacts;
using static Microsoft.CodeAnalysis.SymbolDisplayFormat;
using static Microsoft.CodeAnalysis.SymbolDisplayMiscellaneousOptions;
using static Macaron.Optics.Generator.DiagnosticDescriptors;
using static Macaron.Optics.Generator.OpticsKind;

namespace Macaron.Optics.Generator;

internal static class SourceGenerationHelper
{
    #region Methods
    public static bool IsOfInvocationCandidate(SyntaxNode syntaxNode)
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

    public static AnalysisResult<TypeContext>? GetTypeAnalysisContext(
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
        if (IsNullableType(typeSymbol))
        {
            return new AnalysisResult<TypeContext>.Failure(Diagnostic.Create(
                descriptor: OpticsTargetTypeCannotBeNullableRule,
                location: typeArgument.GetLocation(),
                messageArgs: [typeArgument]
            ));
        }

        // with 문을 지원하는 형식만 사용한다.
        if (typeSymbol is { IsRecord: false, TypeKind: not TypeKind.Struct })
        {
            return new AnalysisResult<TypeContext>.Failure(Diagnostic.Create(
                descriptor: OpticsTargetTypeMustSupportWithExpressionRule,
                location: typeArgument.GetLocation(),
                messageArgs: [typeArgument]
            ));
        }

        var typeContext = type switch
        {
            lensOfType => new TypeContext(Kind: Lens, Symbol: typeSymbol),
            optionalOfType => new TypeContext(Kind: Optional, Symbol: typeSymbol),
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

    public static AnalysisResult<AttributeContext>? GetAttributeContext(
        GeneratorAttributeSyntaxContext context,
        OpticsKind kind,
        CancellationToken cancellationToken
    )
    {
        if (context.Attributes.Length != 1)
        {
            return null;
        }

        if (context.TargetSymbol is not INamedTypeSymbol containingTypeSymbol)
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

        if (IsNullableType(typeSymbol))
        {
            return new AnalysisResult<AttributeContext>.Failure(Diagnostic.Create(
                descriptor: OpticsTargetTypeCannotBeNullableRule,
                location,
                messageArgs: [typeSymbol]
            ));
        }

        if (typeSymbol is { IsRecord: false, TypeKind: not TypeKind.Struct })
        {
            return new AnalysisResult<AttributeContext>.Failure(Diagnostic.Create(
                descriptor: OpticsAttributeTargetMustSupportWithExpressionRule,
                location,
                messageArgs: [typeSymbol]
            ));
        }

        var attributeContext = kind switch
        {
            Lens => (AttributeContext)new LensOfAttributeContext(
                ContainingTypeSymbol: containingTypeSymbol,
                TypeSymbol: typeSymbol
            ),
            Optional => new OptionalOfAttributeContext(
                ContainingTypeSymbol: containingTypeSymbol,
                TypeSymbol: typeSymbol
            ),
            _ => throw new InvalidOperationException($"Invalid optics kind: {kind}"),
        };

        return new AnalysisResult<AttributeContext>.Success(attributeContext);
    }

    public static OfGenerationModel CreateOfGenerationModel(
        ImmutableArray<TypeContext> typeContexts,
        CancellationToken cancellationToken
    )
    {
        var lensTypes = ImmutableArray.CreateBuilder<TypeGenerationModel>();
        var optionalTypes = ImmutableArray.CreateBuilder<TypeGenerationModel>();
        var visitedLensTypes = new HashSet<INamedTypeSymbol>(SymbolEqualityComparer.Default);
        var visitedOptionalTypes = new HashSet<INamedTypeSymbol>(SymbolEqualityComparer.Default);
        var typeGenerationModels = new Dictionary<INamedTypeSymbol, TypeGenerationModel>(
            SymbolEqualityComparer.Default
        );

        foreach (var typeContext in typeContexts)
        {
            cancellationToken.ThrowIfCancellationRequested();

            switch (typeContext)
            {
                case { Kind: Lens, Symbol: { } symbol }:
                {
                    AppendTypeGenerationModel(
                        symbol,
                        builder: lensTypes,
                        visitedLensTypes,
                        typeGenerationModels,
                        cancellationToken
                    );

                    break;
                }
                case { Kind: Optional, Symbol: { } symbol }:
                {
                    AppendTypeGenerationModel(
                        symbol,
                        builder: optionalTypes,
                        visitedOptionalTypes,
                        typeGenerationModels,
                        cancellationToken
                    );

                    break;
                }
                default:
                    throw new InvalidOperationException($"Invalid optics kind: {typeContext.Kind}");
            }
        }

        cancellationToken.ThrowIfCancellationRequested();

        lensTypes.Sort(static (x, y) => string.CompareOrdinal(x.FullyQualifiedName, y.FullyQualifiedName));
        optionalTypes.Sort(static (x, y) => string.CompareOrdinal(x.FullyQualifiedName, y.FullyQualifiedName));

        return new OfGenerationModel(
            LensTypes: lensTypes.ToImmutable(),
            OptionalTypes: optionalTypes.ToImmutable()
        );

        #region Local Functions
        static void AppendTypeGenerationModel(
            INamedTypeSymbol typeSymbol,
            ImmutableArray<TypeGenerationModel>.Builder builder,
            HashSet<INamedTypeSymbol> visitedTypes,
            Dictionary<INamedTypeSymbol, TypeGenerationModel> typeGenerationModels,
            CancellationToken cancellationToken
        )
        {
            if (!visitedTypes.Add(typeSymbol))
            {
                return;
            }

            if (!typeGenerationModels.TryGetValue(typeSymbol, out var typeModel))
            {
                typeModel = CreateTypeGenerationModel(
                    typeSymbol,
                    cancellationToken,
                    assemblyIdentity: typeSymbol.ContainingAssembly?.ToString()
                );
                typeGenerationModels.Add(typeSymbol, typeModel);
            }

            if (!typeModel.Members.IsEmpty)
            {
                builder.Add(typeModel);
            }
        }
        #endregion
    }

    public static AttributeGenerationModel CreateAttributeGenerationModel(
        AttributeContext attributeContext,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var (kind, containingTypeSymbol, typeSymbol) = attributeContext switch
        {
            LensOfAttributeContext context => (
                Lens,
                context.ContainingTypeSymbol,
                context.TypeSymbol
            ),
            OptionalOfAttributeContext context => (
                Optional,
                context.ContainingTypeSymbol,
                context.TypeSymbol
            ),
            _ => throw new InvalidOperationException($"Invalid attribute context: {attributeContext}"),
        };
        var containingTypes = new Stack<INamedTypeSymbol>();

        for (var current = containingTypeSymbol; current != null; current = current.ContainingType)
        {
            cancellationToken.ThrowIfCancellationRequested();
            containingTypes.Push(current);
        }

        var typeDeclarations = ImmutableArray.CreateBuilder<string>(containingTypes.Count);

        foreach (var containingType in containingTypes)
        {
            cancellationToken.ThrowIfCancellationRequested();
            typeDeclarations.Add(GetPartialTypeDeclarationString(containingType));
        }

        return new AttributeGenerationModel(
            Kind: kind,
            NamespaceName: containingTypeSymbol.ContainingNamespace.IsGlobalNamespace
                ? null
                : containingTypeSymbol.ContainingNamespace.ToDisplayString(),
            TypeDeclarations: typeDeclarations.MoveToImmutable(),
            HintName: HintNameFactory.Create(containingTypeSymbol),
            TargetType: CreateTypeGenerationModel(typeSymbol, cancellationToken)
        );

        #region Local Functions
        static string GetPartialTypeDeclarationString(INamedTypeSymbol typeSymbol)
        {
            var typeKindString = GetTypeKindString(typeSymbol);
            var typeNameString = typeSymbol.ToDisplayString(MinimallyQualifiedFormat);

            return $"partial {typeKindString} {typeNameString}";
        }

        static string GetTypeKindString(INamedTypeSymbol typeSymbol)
        {
            if (typeSymbol.IsRecord)
            {
                return typeSymbol.TypeKind is TypeKind.Struct ? "record struct" : "record";
            }

            return typeSymbol.TypeKind switch
            {
                TypeKind.Class => "class",
                TypeKind.Struct => "struct",
                TypeKind.Interface => "interface",
                _ => throw new InvalidOperationException($"Invalid type kind: {typeSymbol.TypeKind}")
            };
        }

        #endregion
    }

    private static bool IsNullableType(INamedTypeSymbol typeSymbol)
    {
        return typeSymbol.NullableAnnotation == NullableAnnotation.Annotated
            || typeSymbol.OriginalDefinition.SpecialType == SpecialType.System_Nullable_T;
    }

    private static TypeGenerationModel CreateTypeGenerationModel(
        INamedTypeSymbol typeSymbol,
        CancellationToken cancellationToken,
        string? assemblyIdentity = null
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var builder = ImmutableArray.CreateBuilder<MemberGenerationModel>();

        for (var current = typeSymbol; current != null; current = current.BaseType)
        {
            cancellationToken.ThrowIfCancellationRequested();

            foreach (var member in current.GetMembers())
            {
                cancellationToken.ThrowIfCancellationRequested();

                if (!IsValidMember(member))
                {
                    continue;
                }

                var isNullable = IsNullable(member);

                builder.Add(new MemberGenerationModel(
                    Name: GetEscapedKeyword(member.Name),
                    TypeName: GetMemberTypeName(member, isNullable),
                    IsNullable: isNullable
                ));
            }
        }

        return new TypeGenerationModel(
            Name: typeSymbol.Name,
            Arity: typeSymbol.Arity,
            FullyQualifiedName: typeSymbol.ToDisplayString(FullyQualifiedFormat),
            Members: builder.ToImmutable()
        )
        {
            AssemblyIdentity = assemblyIdentity,
        };

        #region Local Functions
        static string GetMemberTypeName(ISymbol symbol, bool isNullable)
        {
            var underlyingType = GetUnderlyingType(symbol is IPropertySymbol propertySymbol
                ? propertySymbol.Type
                : ((IFieldSymbol)symbol).Type
            );
            var format = FullyQualifiedFormat.WithMiscellaneousOptions(isNullable
                ? None
                : IncludeNullableReferenceTypeModifier
            );

            return underlyingType.ToDisplayString(format);

            #region Local Functions
            static ISymbol GetUnderlyingType(ISymbol symbol)
            {
                return symbol
                    is INamedTypeSymbol { ConstructedFrom.SpecialType: SpecialType.System_Nullable_T } namedTypeSymbol
                    ? namedTypeSymbol.TypeArguments[0]
                    : symbol;
            }
            #endregion
        }

        static bool IsNullable(ISymbol symbol)
        {
            return symbol is
                IPropertySymbol { Type.NullableAnnotation: NullableAnnotation.Annotated } or
                IFieldSymbol { Type.NullableAnnotation: NullableAnnotation.Annotated };
        }
        #endregion
    }

    private static bool IsValidMember(ISymbol member)
    {
        if (member.DeclaredAccessibility != Accessibility.Public)
        {
            return false;
        }

        return (member is IPropertySymbol propertySymbol && IsValidProperty(propertySymbol))
            || (member is IFieldSymbol fieldSymbol && IsValidField(fieldSymbol));
    }

    private static bool IsValidProperty(IPropertySymbol propertySymbol)
    {
        if (propertySymbol.IsStatic ||
            propertySymbol.GetMethod is null ||
            propertySymbol.IsIndexer
        )
        {
            return false;
        }

        return propertySymbol.SetMethod is { DeclaredAccessibility: Accessibility.Public };
    }

    private static bool IsValidField(IFieldSymbol fieldSymbol)
    {
        return fieldSymbol is
        {
            IsConst: false,
            IsStatic: false,
            IsReadOnly: false,
        };
    }

    private static string GetEscapedKeyword(string keyword)
    {
        return GetKeywordKind(keyword) != SyntaxKind.None || GetContextualKeywordKind(keyword) != SyntaxKind.None
            ? "@" + keyword
            : keyword;
    }
    #endregion
}
