using System.Collections.Immutable;
using Macaron.Optics.Generator;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Text;

using static Macaron.Optics.Tests.GeneratorTestCompilation;

namespace Macaron.Optics.Tests;

[TestFixture]
public class GeneratorIncrementalTests
{
    [Test]
    public void LensGenerator_When_UnrelatedInvocationIsAdded_Should_CacheOutput()
    {
        const string sourceCode =
            """
            namespace Macaron.Optics.Tests;

            public partial record Person(string Name);

            public static class Usage
            {
                public static void Use()
                {
                    _ = Lens.Of<Person>();
                }
            }
            """;
        const string unrelatedSourceCode =
            """

            public static class Unrelated
            {
                public static void Call()
                {
                    _ = new object().ToString();
                }
            }
            """;

        var result = RunAfterAppendingSource<LensGenerator>(
            sourceCode,
            unrelatedSourceCode
        );

        AssertOutputWasCached(result);
    }

    [Test]
    public void LensGenerator_When_DuplicateRequestIsAdded_Should_CacheOutput()
    {
        const string sourceCode =
            """
            namespace Macaron.Optics.Tests;

            public partial record Person(string Name);

            public static class Usage
            {
                public static void Use()
                {
                    _ = Lens.Of<Person>();
                }
            }
            """;
        const string duplicateRequestSourceCode =
            """

            public static class AnotherUsage
            {
                public static void Use()
                {
                    _ = Lens.Of<Person>();
                }
            }
            """;

        var result = RunAfterAppendingSource<LensGenerator>(
            sourceCode,
            duplicateRequestSourceCode
        );

        Assert.That(result.GeneratedSources, Has.Length.EqualTo(1));
        AssertOutputWasCached(result);
    }

    [Test]
    public void LensGenerator_When_RequestOrderChanges_Should_CacheOutput()
    {
        const string sourceCode =
            """
            namespace Macaron.Optics.Tests;

            public partial record Person(string Name);
            public partial record Address(string City);

            public static class Usage
            {
                public static void Use()
                {
                    _ = Lens.Of<Person>();
                    _ = Lens.Of<Address>();
                }
            }
            """;
        const string updatedSourceCode =
            """
            namespace Macaron.Optics.Tests;

            public partial record Person(string Name);
            public partial record Address(string City);

            public static class Usage
            {
                public static void Use()
                {
                    _ = Lens.Of<Address>();
                    _ = Lens.Of<Person>();
                }
            }
            """;

        var result = RunAfterSourceChange<LensGenerator>(
            sourceCode,
            updatedSourceCode
        );

        AssertOutputWasCached(result);
    }

    [Test]
    public void LensGenerator_When_TargetMemberIsAdded_Should_RegenerateOutput()
    {
        const string sourceCode =
            """
            namespace Macaron.Optics.Tests;

            public partial record Person(string Name);

            public static class Usage
            {
                public static void Use()
                {
                    _ = Lens.Of<Person>();
                }
            }
            """;
        const string addedMemberSourceCode =
            """

            public partial record Person
            {
                public int Age { get; init; }
            }
            """;

        var result = RunAfterAppendingSource<LensGenerator>(
            sourceCode,
            addedMemberSourceCode
        );
        var outputReasons = GetOutputReasons(result);
        var generatedCode = result.GeneratedSources.Single().SourceText.ToString();

        Assert.Multiple(() =>
        {
            Assert.That(result.Exception, Is.Null);
            Assert.That(outputReasons, Has.Some.Not.EqualTo(IncrementalStepRunReason.Cached));
            Assert.That(generatedCode, Does.Contain(" Age("));
        });
    }

    [Test]
    public void LensGenerator_When_OneTargetChanges_Should_CacheOtherTypeModel()
    {
        const string sourceCode =
            """
            namespace Macaron.Optics.Tests;

            public partial record Person(string Name);
            public partial record Address(string City);

            public static class Usage
            {
                public static void Use()
                {
                    _ = Lens.Of<Person>();
                    _ = Lens.Of<Address>();
                }
            }
            """;
        const string addedMemberSourceCode =
            """

            public partial record Person
            {
                public int Age { get; init; }
            }
            """;

        var result = RunAfterAppendingSource<LensGenerator>(
            sourceCode,
            addedMemberSourceCode
        );
        var typeOutputs = result
            .TrackedSteps["LensTypeGenerationModel"]
            .SelectMany(static step => step.Outputs)
            .Select(static output => (
                Model: (TypeGenerationModel)output.Value,
                output.Reason
            ))
            .ToImmutableArray();
        var addressOutput = typeOutputs.Single(static output =>
            output.Model.FullyQualifiedName.EndsWith(".Address", StringComparison.Ordinal)
        );
        var personOutput = typeOutputs.Single(static output =>
            output.Model.FullyQualifiedName.EndsWith(".Person", StringComparison.Ordinal)
        );
        var addressSource = result.GeneratedSources.Single(static source =>
            source.SourceText.ToString().Contains("Address")
        );
        var personSource = result.GeneratedSources.Single(static source =>
            source.SourceText.ToString().Contains("Person")
        );

        Assert.Multiple(() =>
        {
            Assert.That(result.Exception, Is.Null);
            Assert.That(result.GeneratedSources, Has.Length.EqualTo(2));
            Assert.That(addressOutput.Reason, Is.EqualTo(IncrementalStepRunReason.Unchanged));
            Assert.That(personOutput.Reason, Is.EqualTo(IncrementalStepRunReason.Modified));
            Assert.That(
                addressSource.HintName,
                Does.StartWith("LensOfExtensions.Address_0.").And.EndWith(".g.cs")
            );
            Assert.That(
                personSource.HintName,
                Does.StartWith("LensOfExtensions.Person_0.").And.EndWith(".g.cs")
            );
            Assert.That(personSource.SourceText.ToString(), Does.Contain(" Age("));
        });
    }

    [Test]
    public void LensGenerator_When_SimpleTypeNamesMatch_Should_GenerateDistinctHintNames()
    {
        const string sourceCode =
            """
            using Macaron.Optics;

            namespace First
            {
                public record Person(string Name);
            }

            namespace Second
            {
                public record Person(string Name);
            }

            public static class Usage
            {
                public static void Use()
                {
                    _ = Lens.Of<First.Person>();
                    _ = Lens.Of<Second.Person>();
                }
            }
            """;

        var result = RunAfterSourceChange<LensGenerator>(
            sourceCode,
            sourceCode
        );
        var hintNames = result.GeneratedSources
            .Select(static source => source.HintName)
            .ToImmutableArray();

        Assert.Multiple(() =>
        {
            Assert.That(result.Exception, Is.Null);
            Assert.That(hintNames, Has.Length.EqualTo(2));
            Assert.That(hintNames, Is.Unique);
            Assert.That(
                hintNames,
                Is.All.StartsWith("LensOfExtensions.Person_0.")
                    .And.All.EndsWith(".g.cs")
            );
        });
    }

    [Test]
    public void LensGenerator_When_TargetAssemblyVersionChanges_Should_UpdateHintNames()
    {
        const string sourceCode =
            """
            using Macaron.Optics;
            using Models;

            public static class Usage
            {
                public static void Use()
                {
                    _ = Lens.Of<Person>();
                    _ = Optional.Of<Person>();
                }
            }
            """;
        var originalReference = CreateTargetReference("1.0.0.0");
        var updatedReference = CreateTargetReference("2.0.0.0");
        var compilation = CreateCompilation(CSharpSyntaxTree.ParseText(sourceCode)).AddReferences(originalReference);
        var updatedCompilation = compilation.ReplaceReference(originalReference, updatedReference);

        var driver = CSharpGeneratorDriver.Create(new LensGenerator()).RunGenerators(compilation);
        var originalResult = driver.GetRunResult().Results.Single();
        var updatedResult = driver.RunGenerators(updatedCompilation).GetRunResult().Results.Single();
        var originalHintNames = originalResult.GeneratedSources.Select(static source => source.HintName);
        var updatedHintNames = updatedResult.GeneratedSources.Select(static source => source.HintName);
        var originalText = originalResult.GeneratedSources.Select(static source => source.SourceText.ToString());
        var updatedText = updatedResult.GeneratedSources.Select(static source => source.SourceText.ToString());

        Assert.Multiple(() =>
        {
            Assert.That(originalResult.Diagnostics, Is.Empty);
            Assert.That(updatedResult.Diagnostics, Is.Empty);
            Assert.That(
                originalHintNames,
                Is.EqualTo(new[]
                {
                    "LensOfExtensions.Person_0.4c29f512.g.cs",
                    "OptionalOfExtensions.Person_0.4c29f512.g.cs",
                })
            );
            Assert.That(
                updatedHintNames,
                Is.EqualTo(new[]
                {
                    "LensOfExtensions.Person_0.0516cd91.g.cs",
                    "OptionalOfExtensions.Person_0.0516cd91.g.cs",
                })
            );
            Assert.That(updatedText, Is.EqualTo(originalText));
        });

        static MetadataReference CreateTargetReference(string version)
        {
            var targetCode =
                $$"""
                [assembly: System.Reflection.AssemblyVersion("{{version}}")]

                namespace Models;

                public record Person(string Name);
                """;
            var targetCompilation = CreateCompilation(CSharpSyntaxTree.ParseText(targetCode))
                .WithAssemblyName("Optics.Models");

            return targetCompilation.ToMetadataReference();
        }
    }

    [Test]
    public void LensOfGenerator_When_UnrelatedClassIsAdded_Should_CacheOutput()
    {
        const string sourceCode =
            """
            namespace Macaron.Optics.Tests;

            public partial record Person(string Name)
            {
                [LensOf]
                public static partial class Lens;
            }
            """;
        const string unrelatedSourceCode =
            """

            public class Unrelated;
            """;

        var result = RunAfterAppendingSource<LensOfGenerator>(
            sourceCode,
            unrelatedSourceCode
        );

        AssertOutputWasCached(result);
    }

    private static void AssertOutputWasCached(GeneratorRunResult result)
    {
        var outputReasons = GetOutputReasons(result);

        Assert.Multiple(() =>
        {
            Assert.That(result.Exception, Is.Null);
            Assert.That(result.GeneratedSources, Is.Not.Empty);
            Assert.That(outputReasons, Is.Not.Empty);
            Assert.That(
                outputReasons,
                Is.All.EqualTo(IncrementalStepRunReason.Cached),
                $"Expected cached generator output, but observed: {string.Join(", ", outputReasons)}"
            );
        });
    }

    private static ImmutableArray<IncrementalStepRunReason> GetOutputReasons(GeneratorRunResult result)
    {
        return result
            .TrackedOutputSteps
            .SelectMany(static pair => pair.Value)
            .SelectMany(static step => step.Outputs)
            .Select(static output => output.Reason)
            .ToImmutableArray();
    }

    private static GeneratorRunResult RunAfterAppendingSource<TGenerator>(
        string sourceCode,
        string appendedSourceCode
    ) where TGenerator : IIncrementalGenerator, new()
    {
        return RunAfterSourceChange<TGenerator>(
            sourceCode,
            sourceCode + appendedSourceCode
        );
    }

    private static GeneratorRunResult RunAfterSourceChange<TGenerator>(
        string sourceCode,
        string updatedSourceCode
    ) where TGenerator : IIncrementalGenerator, new()
    {
        var syntaxTree = CSharpSyntaxTree.ParseText(sourceCode);
        var compilation = CreateCompilation(syntaxTree);
        GeneratorDriver driver = CSharpGeneratorDriver.Create(
            generators: [new TGenerator().AsSourceGenerator()],
            additionalTexts: [],
            parseOptions: null,
            optionsProvider: null,
            driverOptions: new GeneratorDriverOptions(
                disabledOutputs: IncrementalGeneratorOutputKind.None,
                trackIncrementalGeneratorSteps: true
            )
        );

        driver = driver.RunGenerators(compilation);

        var updatedSyntaxTree = syntaxTree.WithChangedText(SourceText.From(updatedSourceCode));
        var updatedCompilation = compilation.ReplaceSyntaxTree(syntaxTree, updatedSyntaxTree);

        driver = driver.RunGenerators(updatedCompilation);

        return driver.GetRunResult().Results.Single();
    }
}
