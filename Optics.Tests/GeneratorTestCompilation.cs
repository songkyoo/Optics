using System.Collections.Immutable;
using Macaron.Functional;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace Macaron.Optics.Tests;

internal static class GeneratorTestCompilation
{
    public static CSharpCompilation CreateCompilation(SyntaxTree syntaxTree)
    {
        var references = AppDomain.CurrentDomain.GetAssemblies()
            .Append(typeof(LensOf<>).Assembly)
            .Append(typeof(LensOfAttribute).Assembly)
            .Append(typeof(Maybe<>).Assembly)
            .Where(static assembly => !assembly.IsDynamic && !string.IsNullOrWhiteSpace(assembly.Location))
            .Select(static assembly => assembly.Location)
            .Distinct(StringComparer.Ordinal)
            .Select(static path => MetadataReference.CreateFromFile(path));

        return CSharpCompilation.Create(
            assemblyName: "Optics.GeneratorTests",
            syntaxTrees: [syntaxTree],
            references: references,
            options: new CSharpCompilationOptions(
                outputKind: OutputKind.DynamicallyLinkedLibrary,
                nullableContextOptions: NullableContextOptions.Enable
            )
        );
    }

    public static (ImmutableArray<Diagnostic> Diagnostics, ImmutableArray<GeneratedSourceResult> Sources)
        RunGenerator<TGenerator>(string sourceCode) where TGenerator : IIncrementalGenerator, new()
    {
        var compilation = CreateCompilation(CSharpSyntaxTree.ParseText(sourceCode));
        var driver = CSharpGeneratorDriver.Create(new TGenerator())
            .RunGeneratorsAndUpdateCompilation(compilation, out var outputCompilation, out var diagnostics);
        var generatedSources = driver.GetRunResult().Results.Single().GeneratedSources;

        return (outputCompilation.GetDiagnostics().AddRange(diagnostics), generatedSources);
    }

    public static void AssertGeneratedCode<TGenerator>(string sourceCode, params string[] expected)
        where TGenerator : IIncrementalGenerator, new()
    {
        var (diagnostics, sources) = RunGenerator<TGenerator>(sourceCode);
        var errors = diagnostics.Where(static diagnostic => diagnostic.Severity == DiagnosticSeverity.Error);
        var actual = sources.Select(static source => source.SourceText.ToString().ReplaceLineEndings());
        var normalizedExpected = expected.Select(static source => source.ReplaceLineEndings());

        Assert.Multiple(() =>
        {
            Assert.That(errors, Is.Empty);
            Assert.That(actual, Is.EqualTo(normalizedExpected));
        });
    }

    public static void AssertDiagnostic<TGenerator>(string sourceCode, string expectedDiagnosticId)
        where TGenerator : IIncrementalGenerator, new()
    {
        var (diagnostics, sources) = RunGenerator<TGenerator>(sourceCode);
        var errorIds = diagnostics
            .Where(static diagnostic => diagnostic.Severity == DiagnosticSeverity.Error)
            .Select(static diagnostic => diagnostic.Id);

        Assert.Multiple(() =>
        {
            Assert.That(errorIds, Is.EqualTo(new[] { expectedDiagnosticId }));
            Assert.That(sources, Is.Empty);
        });
    }
}
