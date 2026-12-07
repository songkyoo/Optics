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

    private const string HidingRecords =
        """
        using Macaron.Optics;

        public record Parent
        {
            public string Value { get; init; } = string.Empty;
        }

        public partial record Child : Parent
        {
            private new int Value { get; init; }
            public int Other { get; init; }

            [LensOf]
            public static partial class NestedLenses
            {
            }
        }

        [LensOf(typeof(Child))]
        public static partial class ChildLenses
        {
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

    [Test]
    public void OfInvocations_When_NewMembersHideBaseMembers_Should_UseMembersClosestToTarget()
    {
        const string sourceCode =
            """
            using Macaron.Functional;
            using Macaron.Optics;

            public record Parent
            {
                public string Value { get; init; } = string.Empty;
                public string Other { get; init; } = string.Empty;
            }

            public record Child : Parent
            {
                public new int Value { get; init; }
                public int Other;
            }

            public static class Usage
            {
                public static Lens<Parent, string> ParentValue = Lens.Of<Parent>().Value();
                public static Lens<Child, int> ChildValue = Lens.Of<Child>().Value();
                public static Optional<Maybe<Child>, int> ChildOther = Optional.Of<Child>().Other();
            }
            """;

        var (diagnostics, sources) = RunGenerator<LensGenerator>(sourceCode);
        var errors = diagnostics.Where(static diagnostic => diagnostic.Severity == DiagnosticSeverity.Error);

        Assert.Multiple(() =>
        {
            Assert.That(errors, Is.Empty);
            Assert.That(sources, Has.Length.EqualTo(3));
        });
    }

    [Test]
    public void OfInvocations_When_AReadOnlyMemberHidesABaseProperty_Should_OmitThatOptic()
    {
        const string sourceCode =
            """
            using Macaron.Optics;

            public record Parent
            {
                public int Value { get; init; }
                public int Other { get; init; }
            }

            public record Child : Parent
            {
                public new int Value { get; }
            }

            public static class Usage
            {
                public static Lens<Child, int> Other = Lens.Of<Child>().Other();
            }
            """;

        var (diagnostics, sources) = RunGenerator<LensGenerator>(sourceCode);
        var errors = diagnostics.Where(static diagnostic => diagnostic.Severity == DiagnosticSeverity.Error);
        var generatedCode = sources.Single().SourceText.ToString();

        Assert.Multiple(() =>
        {
            Assert.That(errors, Is.Empty);
            Assert.That(generatedCode, Does.Not.Contain(" Value("));
        });
    }

    [Test]
    public void OfInvocations_When_APrivateMemberHidesABaseProperty_Should_UseVisibleBaseProperty()
    {
        var sourceCode = HidingRecords + "\n\n" +
            """
            public partial record Child
            {
                public static Lens<Child, string> CreateValueLens() => Lens.Of<Child>().Value();
            }
            """;

        var (diagnostics, sources) = RunGenerator<LensGenerator>(sourceCode);
        var errors = diagnostics.Where(static diagnostic => diagnostic.Severity == DiagnosticSeverity.Error);

        Assert.Multiple(() =>
        {
            Assert.That(errors, Is.Empty);
            Assert.That(sources, Has.Length.EqualTo(1));
        });
    }

    [Test]
    public void Attributes_When_APrivateMemberHidesABaseProperty_Should_ResolveUsingAttributedClassScope()
    {
        var sourceCode = HidingRecords + "\n\n" +
            """
            public static class Usage
            {
                public static Lens<Child, string> Value = ChildLenses.Value;
                public static Lens<Child, int> Other = Child.NestedLenses.Other;
            }
            """;

        var (diagnostics, sources) = RunGenerator<LensOfGenerator>(sourceCode);
        var errors = diagnostics.Where(static diagnostic => diagnostic.Severity == DiagnosticSeverity.Error);
        var nestedSource = sources.Single(static source =>
            source.HintName.StartsWith("NestedLenses_", StringComparison.Ordinal)
        );
        var generatedCode = nestedSource.SourceText.ToString();

        Assert.Multiple(() =>
        {
            Assert.That(errors, Is.Empty);
            Assert.That(sources, Has.Length.EqualTo(2));
            Assert.That(generatedCode, Does.Not.Contain(" Value ="));
        });
    }

    [Test]
    public void OfInvocations_When_OverrideInheritsSetter_Should_GenerateWritableOptic()
    {
        const string sourceCode =
            """
            using Macaron.Optics;

            public record Parent
            {
                public virtual string Value { get; init; } = string.Empty;
            }

            public record Child : Parent
            {
                public override string Value => base.Value;
            }

            public static class Usage
            {
                public static Child SetValue(Child source) => Lens.Of<Child>().Value().Set(source, "updated");
            }
            """;

        var (diagnostics, sources) = RunGenerator<LensGenerator>(sourceCode);
        var errors = diagnostics.Where(static diagnostic => diagnostic.Severity == DiagnosticSeverity.Error);

        Assert.Multiple(() =>
        {
            Assert.That(errors, Is.Empty);
            Assert.That(sources, Has.Length.EqualTo(1));
        });
    }
}
