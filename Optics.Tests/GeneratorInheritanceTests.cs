using Macaron.Optics.Generator;
using Microsoft.CodeAnalysis;

using static Macaron.Optics.Tests.GeneratorTestCompilation;

namespace Macaron.Optics.Tests;

[TestFixture]
public class GeneratorInheritanceTests
{
    private const string RecordHierarchy =
        """
        using Macaron.Optics;

        public record Parent<T>
        {
            public virtual T Value { get; init; } = default!;
            public int Inherited { get; init; }
        }

        public record Middle : Parent<string>
        {
            public override string Value { get; init; } = string.Empty;
        }

        public record Child : Middle
        {
            public override string Value { get; init; } = string.Empty;
        }
        """;

    [Test]
    public void OfInvocations_When_PropertyIsOverriddenThroughSeveralTypes_Should_GenerateOneOptic()
    {
        var sourceCode = RecordHierarchy + "\n\n" +
            """
            public static class Usage
            {
                public static void Use()
                {
                    _ = Lens.Of<Child>().Value();
                    _ = Optional.Of<Child>().Value();
                    _ = Lens.Of<Child>().Inherited();
                    _ = Optional.Of<Child>().Inherited();
                }
            }
            """;

        var (diagnostics, sources) = RunGenerator<LensGenerator>(sourceCode);
        var errors = diagnostics.Where(static diagnostic => diagnostic.Severity == DiagnosticSeverity.Error);

        Assert.Multiple(() =>
        {
            Assert.That(errors, Is.Empty);
            Assert.That(sources, Has.Length.EqualTo(2));
        });
    }

    [Test]
    public void Attributes_When_PropertyIsOverriddenThroughSeveralTypes_Should_GenerateOneOptic()
    {
        var sourceCode = RecordHierarchy + "\n\n" +
            """
            [LensOf(typeof(Child))]
            public static partial class ChildLenses
            {
            }

            [OptionalOf(typeof(Child))]
            public static partial class ChildOptionals
            {
            }

            public static class Usage
            {
                public static void Use()
                {
                    _ = ChildLenses.Value;
                    _ = ChildOptionals.Value;
                    _ = ChildLenses.Inherited;
                    _ = ChildOptionals.Inherited;
                }
            }
            """;

        var (diagnostics, sources) = RunGenerator<LensOfGenerator>(sourceCode);
        var errors = diagnostics.Where(static diagnostic => diagnostic.Severity == DiagnosticSeverity.Error);

        Assert.Multiple(() =>
        {
            Assert.That(errors, Is.Empty);
            Assert.That(sources, Has.Length.EqualTo(2));
        });
    }
}
