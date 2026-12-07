using Macaron.Functional;

using static Macaron.Functional.Maybe;

namespace Macaron.Optics.Tests;

public partial class LensTests
{
    [Test]
    public void When_ModifyingThroughLens_Should_SetModifiedValue()
    {
        var person = new Person(Name: "alice", Age: 30, Address: null);

        var fromValue = Person.Lens.Name.Modify(person, name => name.ToUpperInvariant());
        var fromSource = Person.Lens.Name.Modify(person, (source, name) => $"{name}-{source.Age}");
        var fromValueWithContext = Person.Lens.Name.Modify(
            person,
            context: "!",
            modifier: static (name, suffix) => name + suffix
        );
        var fromSourceWithContext = Person.Lens.Name.Modify(
            person,
            context: 12,
            modifier: static (source, name, increment) => $"{name}-{source.Age + increment}"
        );

        Assert.Multiple(() =>
        {
            Assert.That(fromValue, Is.EqualTo(person with { Name = "ALICE" }));
            Assert.That(fromSource, Is.EqualTo(person with { Name = "alice-30" }));
            Assert.That(fromValueWithContext, Is.EqualTo(person with { Name = "alice!" }));
            Assert.That(fromSourceWithContext, Is.EqualTo(person with { Name = "alice-42" }));
        });
    }

    [Test]
    public void When_OptionalModifierReturnsJust_Should_SetModifiedValue()
    {
        var address = new Address("Main", "Seoul");
        var person = new Person(Name: "Alice", Age: 30, Address: address);

        var fromValue = AddressOptional.Modify(person, current => Just(current with { Street = "Oak" }));
        var fromSource = AddressOptional.Modify(
            person,
            (source, current) => Just(current with { Street = source.Name })
        );
        var fromValueWithContext = AddressOptional.Modify(
            person,
            context: "Elm",
            modifier: static (current, street) => Just(current with { Street = street })
        );
        var fromSourceWithContext = AddressOptional.Modify(
            person,
            context: "Oak",
            modifier: static (source, current, suffix) => Just(current with { Street = $"{source.Name}-{suffix}" })
        );

        Assert.Multiple(() =>
        {
            Assert.That(fromValue, Is.EqualTo(person with { Address = address with { Street = "Oak" } }));
            Assert.That(fromSource, Is.EqualTo(person with { Address = address with { Street = "Alice" } }));
            Assert.That(fromValueWithContext, Is.EqualTo(person with { Address = address with { Street = "Elm" } }));
            Assert.That(fromSourceWithContext, Is.EqualTo(person with { Address = address with { Street = "Alice-Oak" } }));
        });
    }

    [Test]
    public void When_ModifyingMissingOptionalValue_Should_SkipModifierAndSetter()
    {
        var person = new Person(Name: "Alice", Age: 30, Address: null);
        var optional = Optional<Person, Address>.Of(
            optionalGetter: AddressOptional.Get,
            setter: (_, _) => throw new AssertionException("Set was called without a value.")
        );

        var fromValue = optional.Modify(
            person,
            _ => throw new AssertionException("The modifier was called without a value.")
        );
        var fromSource = optional.Modify(
            person,
            (_, _) => throw new AssertionException("The modifier was called without a value.")
        );
        var fromValueWithContext = optional.Modify(
            person,
            context: "Oak",
            modifier: static (_, _) => throw new AssertionException("The modifier was called without a value.")
        );
        var fromSourceWithContext = optional.Modify(
            person,
            context: "Oak",
            modifier: static (_, _, _) => throw new AssertionException("The modifier was called without a value.")
        );

        Assert.Multiple(() =>
        {
            Assert.That(fromValue, Is.SameAs(person));
            Assert.That(fromSource, Is.SameAs(person));
            Assert.That(fromValueWithContext, Is.SameAs(person));
            Assert.That(fromSourceWithContext, Is.SameAs(person));
        });
    }

    [Test]
    public void When_OptionalModifierReturnsNothing_Should_SkipSetter()
    {
        var person = new Person(Name: "Alice", Age: 30, Address: new Address("Main", "Seoul"));
        var optional = Optional<Person, Address>.Of(
            optionalGetter: AddressOptional.Get,
            setter: (_, _) => throw new AssertionException("Set was called after cancellation.")
        );
        var modifierCalls = 0;
        Func<Maybe<Address>> cancel = Cancel;

        var fromValue = optional.Modify(person, _ => Cancel());
        var fromSource = optional.Modify(person, (_, _) => Cancel());
        var fromValueWithContext = optional.Modify(person, cancel, static (_, callback) => callback());
        var fromSourceWithContext = optional.Modify(person, cancel, static (_, _, callback) => callback());

        Assert.Multiple(() =>
        {
            Assert.That(modifierCalls, Is.EqualTo(4));
            Assert.That(fromValue, Is.SameAs(person));
            Assert.That(fromSource, Is.SameAs(person));
            Assert.That(fromValueWithContext, Is.SameAs(person));
            Assert.That(fromSourceWithContext, Is.SameAs(person));
        });

        Maybe<Address> Cancel()
        {
            modifierCalls++;
            return Nothing<Address>();
        }
    }

    [Test]
    public void When_ModifyingThroughIso_Should_ConstructFromModifiedValue()
    {
        const int source = 12;

        var fromValue = IntegerTextIso.Modify(source, text => text + "4");
        var fromSource = IntegerTextIso.Modify(source, (original, text) => $"{text}{original + 1}");
        var fromValueWithContext = IntegerTextIso.Modify(source, "3", static (text, digit) => text + digit);
        var fromSourceWithContext = IntegerTextIso.Modify(
            source,
            context: 8,
            modifier: static (original, text, increment) => $"{text}{original + increment}"
        );

        Assert.Multiple(() =>
        {
            Assert.That(fromValue, Is.EqualTo(124));
            Assert.That(fromSource, Is.EqualTo(1213));
            Assert.That(fromValueWithContext, Is.EqualTo(123));
            Assert.That(fromSourceWithContext, Is.EqualTo(1220));
        });
    }

    [Test]
    public void When_PrismModifierReturnsJust_Should_ConstructWithoutMatchingAgain()
    {
        const string source = "10";
        var calls = new List<string>();
        var prism = Prism<string, int>.Of(
            optionalGetter: text =>
            {
                calls.Add("Get");
                return IntegerPrism.Get(text);
            },
            constructor: value =>
            {
                calls.Add("Construct");
                return IntegerPrism.Construct(value);
            }
        );

        var fromValue = prism.Modify(source, value => Just(value + 5));
        var fromSource = prism.Modify(source, (original, value) => Just(value + original.Length));
        var fromValueWithContext = prism.Modify(
            source,
            context: 20,
            modifier: static (value, increment) => Just(value + increment)
        );
        var fromSourceWithContext = prism.Modify(
            source,
            context: 3,
            modifier: static (original, value, increment) => Just(value + original.Length * increment)
        );

        Assert.Multiple(() =>
        {
            Assert.That(fromValue, Is.EqualTo("15"));
            Assert.That(fromSource, Is.EqualTo("12"));
            Assert.That(fromValueWithContext, Is.EqualTo("30"));
            Assert.That(fromSourceWithContext, Is.EqualTo("16"));
            Assert.That(calls, Is.EqualTo(new[]
            {
                "Get", "Construct",
                "Get", "Construct",
                "Get", "Construct",
                "Get", "Construct"
            }));
        });
    }

    [Test]
    public void When_ModifyingUnmatchedPrism_Should_SkipModifierAndConstructor()
    {
        const string source = "unmatched";
        var prism = Prism<string, int>.Of(
            optionalGetter: IntegerPrism.Get,
            constructor: _ => throw new AssertionException("Construct was called without a match.")
        );

        var fromValue = prism.Modify(
            source,
            _ => throw new AssertionException("The modifier was called without a match.")
        );
        var fromSource = prism.Modify(
            source,
            (_, _) => throw new AssertionException("The modifier was called without a match.")
        );
        var fromValueWithContext = prism.Modify(
            source,
            context: 5,
            modifier: static (_, _) => throw new AssertionException("The modifier was called without a match.")
        );
        var fromSourceWithContext = prism.Modify(
            source,
            context: 5,
            modifier: static (_, _, _) => throw new AssertionException("The modifier was called without a match.")
        );

        Assert.Multiple(() =>
        {
            Assert.That(fromValue, Is.SameAs(source));
            Assert.That(fromSource, Is.SameAs(source));
            Assert.That(fromValueWithContext, Is.SameAs(source));
            Assert.That(fromSourceWithContext, Is.SameAs(source));
        });
    }

    [Test]
    public void When_PrismModifierReturnsNothing_Should_SkipConstructor()
    {
        const string source = "10";
        var prism = Prism<string, int>.Of(
            optionalGetter: IntegerPrism.Get,
            constructor: _ => throw new AssertionException("Construct was called after cancellation.")
        );
        var modifierCalls = 0;
        Func<Maybe<int>> cancel = Cancel;

        var fromValue = prism.Modify(source, _ => Cancel());
        var fromSource = prism.Modify(source, (_, _) => Cancel());
        var fromValueWithContext = prism.Modify(source, cancel, static (_, callback) => callback());
        var fromSourceWithContext = prism.Modify(source, cancel, static (_, _, callback) => callback());

        Assert.Multiple(() =>
        {
            Assert.That(modifierCalls, Is.EqualTo(4));
            Assert.That(fromValue, Is.SameAs(source));
            Assert.That(fromSource, Is.SameAs(source));
            Assert.That(fromValueWithContext, Is.SameAs(source));
            Assert.That(fromSourceWithContext, Is.SameAs(source));
        });

        Maybe<int> Cancel()
        {
            modifierCalls++;
            return Nothing<int>();
        }
    }
}
