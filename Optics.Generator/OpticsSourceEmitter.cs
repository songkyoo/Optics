using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Text;

using static Macaron.Optics.Generator.OpticsKind;

namespace Macaron.Optics.Generator;

internal static class OpticsSourceEmitter
{
    #region Constants
    private const string LensOfTypeString = "global::Macaron.Optics.Lens";
    private const string OptionalOfTypeString = "global::Macaron.Optics.Optional";
    private const string MaybeTypeString = "global::Macaron.Functional.Maybe";

    private const string Indent = "    ";
    #endregion

    #region Methods
    public static void AddOfSource(
        SourceProductionContext sourceProductionContext,
        string ofTypeName,
        TypeGenerationModel typeModel,
        OpticsKind kind
    )
    {
        var cancellationToken = sourceProductionContext.CancellationToken;

        cancellationToken.ThrowIfCancellationRequested();

        if (typeModel.Members.IsDefaultOrEmpty)
        {
            return;
        }

        var stringBuilder = CreateStringBuilderWithFileHeader();
        var typeIndent = Indent;
        var memberIndent = $"{typeIndent}{Indent}";
        var bodyIndent = $"{memberIndent}{Indent}";

        // 네임스페이스를 연다.
        stringBuilder.AppendLine($"namespace Macaron.Optics");
        stringBuilder.AppendLine($"{{");

        // 확장 메서드를 담는 클래스를 연다.
        stringBuilder.AppendLine($"{typeIndent}internal static partial class {ofTypeName}Extensions");
        stringBuilder.AppendLine($"{typeIndent}{{");

        var fullyQualifiedName = typeModel.FullyQualifiedName;

        for (var i = 0; i < typeModel.Members.Length; ++i)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var member = typeModel.Members[i];
            var opticType = GetOpticType(typeModel, member, kind);

            stringBuilder.AppendLine($"{memberIndent}public static {opticType} {member.Name}(");
            stringBuilder.AppendLine($"{bodyIndent}this {ofTypeName}<{fullyQualifiedName}> {char.ToLower(ofTypeName[0])}{ofTypeName[1..]}");
            stringBuilder.AppendLine($"{memberIndent})");
            stringBuilder.AppendLine($"{memberIndent}{{");

            stringBuilder.Append($"{bodyIndent}return ");
            AppendFactoryCall(stringBuilder, typeModel, member, kind, bodyIndent);

            stringBuilder.AppendLine($"{memberIndent}}}");

            if (i < typeModel.Members.Length - 1)
            {
                stringBuilder.AppendLine();
            }
        }

        // 확장 메서드를 담는 클래스를 닫는다.
        stringBuilder.AppendLine($"{typeIndent}}}");

        // 네임스페이스를 닫는다.
        stringBuilder.AppendLine($"}}");

        var hintName = HintNameFactory.Create(
            typeModel.Name,
            typeModel.Arity,
            fullyQualifiedName,
            typeModel.AssemblyIdentity
        );

        sourceProductionContext.AddSource(
            hintName: $"{ofTypeName}Extensions.{hintName}",
            sourceText: SourceText.From(stringBuilder.ToString(), Encoding.UTF8)
        );
    }

    public static void AddAttributeSource(
        SourceProductionContext sourceProductionContext,
        AttributeGenerationModel generationModel
    )
    {
        var cancellationToken = sourceProductionContext.CancellationToken;

        cancellationToken.ThrowIfCancellationRequested();

        var typeModel = generationModel.TargetType;

        if (typeModel.Members.IsDefaultOrEmpty)
        {
            return;
        }

        var stringBuilder = CreateStringBuilderWithFileHeader();

        // 네임스페이스를 연다.
        var hasNamespace = generationModel.NamespaceName is not null;

        if (hasNamespace)
        {
            stringBuilder.AppendLine($"namespace {generationModel.NamespaceName}");
            stringBuilder.AppendLine($"{{");
        }

        var depthSpacerText = hasNamespace ? Indent : "";

        // 바깥 타입부터 선언을 연다.
        foreach (var typeDeclaration in generationModel.TypeDeclarations)
        {
            cancellationToken.ThrowIfCancellationRequested();

            stringBuilder.AppendLine($"{depthSpacerText}{typeDeclaration}");
            stringBuilder.AppendLine($"{depthSpacerText}{{");

            depthSpacerText += Indent;
        }

        // 멤버별 optic을 출력한다.
        for (var i = 0; i < typeModel.Members.Length; ++i)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var member = typeModel.Members[i];
            var opticType = GetOpticType(typeModel, member, generationModel.Kind);

            stringBuilder.Append($"{depthSpacerText}public static readonly {opticType} {member.Name} = ");
            AppendFactoryCall(
                stringBuilder,
                typeModel,
                member,
                generationModel.Kind,
                depthSpacerText
            );

            if (i < typeModel.Members.Length - 1)
            {
                stringBuilder.AppendLine();
            }
        }

        // 안쪽 타입부터 선언을 닫는다.
        for (var i = 0; i < generationModel.TypeDeclarations.Length; ++i)
        {
            cancellationToken.ThrowIfCancellationRequested();

            depthSpacerText = depthSpacerText[..^Indent.Length];
            stringBuilder.AppendLine($"{depthSpacerText}}}");
        }

        // 네임스페이스를 닫는다.
        if (hasNamespace)
        {
            stringBuilder.AppendLine($"}}");
        }

        sourceProductionContext.AddSource(
            hintName: generationModel.HintName,
            sourceText: SourceText.From(stringBuilder.ToString(), Encoding.UTF8)
        );
    }

    private static string GetOpticType(
        TypeGenerationModel typeModel,
        MemberGenerationModel member,
        OpticsKind kind
    )
    {
        return (kind, member.IsNullable) switch
        {
            (Lens, false) => $"{LensOfTypeString}<{typeModel.FullyQualifiedName}, {member.TypeName}>",
            (Lens, true) => $"{LensOfTypeString}<{typeModel.FullyQualifiedName}, {MaybeTypeString}<{member.TypeName}>>",
            (Optional, false) => $"{OptionalOfTypeString}<{MaybeTypeString}<{typeModel.FullyQualifiedName}>, {member.TypeName}>",
            (Optional, true) => $"{LensOfTypeString}<{MaybeTypeString}<{typeModel.FullyQualifiedName}>, {MaybeTypeString}<{member.TypeName}>>",
            _ => throw new InvalidOperationException($"Invalid optics kind: {kind}"),
        };
    }

    private static void AppendFactoryCall(
        StringBuilder stringBuilder,
        TypeGenerationModel typeModel,
        MemberGenerationModel member,
        OpticsKind kind,
        string indentation
    )
    {
        stringBuilder.AppendLine($"{GetOpticType(typeModel, member, kind)}.Of(");

        switch (kind, member.IsNullable)
        {
            case (Lens, false):
            {
                stringBuilder.AppendLine($"{indentation}{Indent}getter: static source => source.{member.Name},");
                stringBuilder.AppendLine($"{indentation}{Indent}setter: static (source, value) => source with");
                stringBuilder.AppendLine($"{indentation}{Indent}{{");
                stringBuilder.AppendLine($"{indentation}{Indent}{Indent}{member.Name} = value,");
                stringBuilder.AppendLine($"{indentation}{Indent}}}");

                break;
            }
            case (Lens, true):
            {
                stringBuilder.AppendLine($"{indentation}{Indent}getter: static source => source is {{ {member.Name}: {{ }} value }}");
                stringBuilder.AppendLine($"{indentation}{Indent}{Indent}? {MaybeTypeString}.Just(value)");
                stringBuilder.AppendLine($"{indentation}{Indent}{Indent}: {MaybeTypeString}.Nothing<{member.TypeName}>(),");
                stringBuilder.AppendLine($"{indentation}{Indent}setter: static (source, value) => source with");
                stringBuilder.AppendLine($"{indentation}{Indent}{{");
                stringBuilder.AppendLine($"{indentation}{Indent}{Indent}{member.Name} = value is {{ IsJust: true, Value: var value2 }} ? value2 : null,");
                stringBuilder.AppendLine($"{indentation}{Indent}}}");

                break;
            }
            case (Optional, false):
            {
                stringBuilder.AppendLine($"{indentation}{Indent}optionalGetter: static source => source.IsJust");
                stringBuilder.AppendLine($"{indentation}{Indent}{Indent}? {MaybeTypeString}.Just(source.Value.{member.Name})");
                stringBuilder.AppendLine($"{indentation}{Indent}{Indent}: {MaybeTypeString}.Nothing<{member.TypeName}>(),");
                AppendOptionalSetter(
                    stringBuilder,
                    typeModel,
                    member,
                    isNullable: false,
                    indentation: $"{indentation}{Indent}"
                );

                break;
            }
            case (Optional, true):
            {
                stringBuilder.AppendLine($"{indentation}{Indent}getter: static source => source is {{ IsJust: true, Value: {{ }} value }}");
                stringBuilder.AppendLine($"{indentation}{Indent}{Indent}? value.{member.Name} is {{ }} value2");
                stringBuilder.AppendLine($"{indentation}{Indent}{Indent}{Indent}? {MaybeTypeString}.Just(value2)");
                stringBuilder.AppendLine($"{indentation}{Indent}{Indent}{Indent}: {MaybeTypeString}.Nothing<{member.TypeName}>()");
                stringBuilder.AppendLine($"{indentation}{Indent}{Indent}: {MaybeTypeString}.Nothing<{member.TypeName}>(),");
                AppendOptionalSetter(
                    stringBuilder,
                    typeModel,
                    member,
                    isNullable: true,
                    indentation: $"{indentation}{Indent}"
                );

                break;
            }
            default:
                throw new InvalidOperationException($"Invalid optics kind: {kind}");
        }

        stringBuilder.AppendLine($"{indentation});");

        #region Local Functions
        static void AppendOptionalSetter(
            StringBuilder stringBuilder,
            TypeGenerationModel typeModel,
            MemberGenerationModel member,
            bool isNullable,
            string indentation
        )
        {
            var valueExpression = isNullable
                ? "value is { IsJust: true, Value: var value2 } ? value2 : null"
                : "value";

            stringBuilder.AppendLine($"{indentation}setter: static (source, value) => source.IsJust");
            stringBuilder.AppendLine($"{indentation}{Indent}? {MaybeTypeString}.Just(source.Value with");
            stringBuilder.AppendLine($"{indentation}{Indent}{{");
            stringBuilder.AppendLine($"{indentation}{Indent}{Indent}{member.Name} = {valueExpression},");
            stringBuilder.AppendLine($"{indentation}{Indent}}})");
            stringBuilder.AppendLine($"{indentation}{Indent}: {MaybeTypeString}.Nothing<{typeModel.FullyQualifiedName}>()");
        }
        #endregion
    }

    private static StringBuilder CreateStringBuilderWithFileHeader()
    {
        var stringBuilder = new StringBuilder();

        stringBuilder.AppendLine("// <auto-generated />");
        stringBuilder.AppendLine("#nullable enable");
        stringBuilder.AppendLine();

        return stringBuilder;
    }
    #endregion
}
