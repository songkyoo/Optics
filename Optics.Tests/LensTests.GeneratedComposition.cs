using Macaron.Functional;

using static Macaron.Functional.Maybe;

namespace Macaron.Optics.Tests;

public partial class LensTests
{
    private static IEnumerable<TestCaseData> GeneratedMaybeOptionalCompositions
    {
        get
        {
            var identity = Optional<Maybe<int>, int>.Of(
                optionalGetter: source => source,
                setter: (_, value) => Just(value)
            );
            var recovering = Optional<Maybe<int>, int>.Of(
                optionalGetter: source => source.IsJust ? source : Just(99),
                setter: (_, value) => value >= 0 ? Just(value + 1) : Nothing<int>()
            );

            yield return new TestCaseData(Optional.Compose(identity, recovering))
                .SetArgDisplayNames("2 optics");
            yield return new TestCaseData(Optional.Compose(identity, identity, recovering))
                .SetArgDisplayNames("3 optics");
        }
    }

    [TestCaseSource(nameof(GeneratedMaybeOptionalCompositions))]
    public void When_GeneratedComposeReadsNothing_Should_PassItToNextOptional(Optional<Maybe<int>, int> composed)
    {
        Assert.That(composed.Get(Nothing<int>()), Is.EqualTo(Just(99)));
    }

    [TestCaseSource(nameof(GeneratedMaybeOptionalCompositions))]
    public void When_GeneratedComposeWritesMissingValue_Should_UseInnermostSetter(Optional<Maybe<int>, int> composed)
    {
        Assert.That(composed.Set(Nothing<int>(), 42), Is.EqualTo(Just(43)));
    }

    [TestCaseSource(nameof(GeneratedMaybeOptionalCompositions))]
    public void When_InnermostSetterReturnsNothing_Should_PreserveOriginalSource(Optional<Maybe<int>, int> composed)
    {
        Assert.That(composed.Set(Just(7), -1), Is.EqualTo(Just(7)));
    }

    [Test]
    public void When_IntermediateSetterReturnsNothing_Should_SkipOuterSetter()
    {
        var outerCalls = 0;
        var outer = Optional<Maybe<int>, int>.Of(
            optionalGetter: source => source,
            setter: (_, value) =>
            {
                outerCalls++;
                return Just(value);
            }
        );
        var middle = Optional<Maybe<int>, int>.Of(
            optionalGetter: source => source,
            setter: (_, _) => Nothing<int>()
        );
        var inner = Optional<Maybe<int>, int>.Of(
            optionalGetter: source => source,
            setter: (_, value) => Just(value)
        );
        var composed = Optional.Compose(outer, middle, inner);

        var result = composed.Set(Just(7), 42);

        Assert.Multiple(() =>
        {
            Assert.That(result, Is.EqualTo(Just(7)));
            Assert.That(outerCalls, Is.Zero);
        });
    }
}
