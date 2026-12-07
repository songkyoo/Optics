using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

using static Microsoft.CodeAnalysis.CSharp.SyntaxFacts;
using static Microsoft.CodeAnalysis.SymbolDisplayFormat;
using static Microsoft.CodeAnalysis.SymbolDisplayMiscellaneousOptions;
using static Macaron.Optics.Generator.OpticsKind;

namespace Macaron.Optics.Generator;

internal static class GenerationModelFactory
{
    #region Methods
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
                        typeContext.LookupScope,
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
                        typeContext.LookupScope,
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
            MemberLookupScope lookupScope,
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
                    lookupScope,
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
            TargetType: CreateTypeGenerationModel(typeSymbol, attributeContext.LookupScope, cancellationToken)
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

    private static TypeGenerationModel CreateTypeGenerationModel(
        INamedTypeSymbol typeSymbol,
        MemberLookupScope lookupScope,
        CancellationToken cancellationToken,
        string? assemblyIdentity = null
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var builder = ImmutableArray.CreateBuilder<MemberGenerationModel>();
        HashSet<IPropertySymbol>? overriddenProperties = null;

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

                if ((!ReferenceEquals(current, typeSymbol) || member is IPropertySymbol { IsOverride: true })
                    && !lookupScope.ResolvesTo(member, typeSymbol, cancellationToken))
                {
                    continue;
                }

                if (member is IPropertySymbol property)
                {
                    if (overriddenProperties?.Contains(property) == true)
                    {
                        continue;
                    }

                    for (
                        var overridden = property.OverriddenProperty;
                        overridden is not null;
                        overridden = overridden.OverriddenProperty
                    )
                    {
                        cancellationToken.ThrowIfCancellationRequested();

                        overriddenProperties ??= new HashSet<IPropertySymbol>(SymbolEqualityComparer.Default);
                        overriddenProperties.Add(overridden);
                    }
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
