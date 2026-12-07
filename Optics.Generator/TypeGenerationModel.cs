using System.Collections.Immutable;

namespace Macaron.Optics.Generator;

public sealed record TypeGenerationModel(
    string Name,
    int Arity,
    string FullyQualifiedName,
    ImmutableArray<MemberGenerationModel> Members
)
{
    // Of<T>()의 hint name에는 대상 타입의 어셈블리 식별자를 사용한다.
    internal string? AssemblyIdentity { get; init; }
}
