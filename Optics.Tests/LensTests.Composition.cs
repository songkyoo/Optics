using Macaron.Functional;

using static Macaron.Functional.Maybe;

namespace Macaron.Optics.Tests;

public partial class LensTests
{
    private static readonly Prism<string, int> IntegerPrism = Prism<string, int>.Of(
        optionalGetter: text => int.TryParse(text, out var value) ? Just(value) : Nothing<int>(),
        constructor: value => value.ToString()
    );

    private static readonly Iso<int, string> IntegerTextIso = Iso<int, string>.Of(
        getter: value => value.ToString(),
        constructor: int.Parse
    );

    private static readonly Optional<Maybe<string>, int> MaybeTextInteger = Optional<Maybe<string>, int>.Of(
        optionalGetter: source => source.IsJust ? IntegerPrism.Get(source.Value) : Nothing<int>(),
        setter: (_, value) => Just(value.ToString())
    );

    [Test]
    public void When_ComposingGeneratedOptics_Should_UpdateNestedStreetOnly()
    {
        var person = new Person("Alice", 30, new Address("Main", "Seoul"));
        var street = Person.Lens.Address.Compose(Address.Optional.Street).ToLens("Unknown");

        var updated = street.Set(person, "Oak");

        Assert.Multiple(() =>
        {
            Assert.That(street.Get(person), Is.EqualTo("Main"));
            Assert.That(updated, Is.EqualTo(person with { Address = new Address("Oak", "Seoul") }));
        });
    }

    [Test]
    public void When_ComposingGeneratedOpticsWithMissingAddress_Should_ReadDefault()
    {
        var person = new Person("Alice", 30, null);
        var street = Optional.Of<Person>().Address()
            .Compose(Address.Optional.Street)
            .ToLens(defaultValue: "Unknown")
            .ToGetter();

        Assert.That(street.Get(Just(person)), Is.EqualTo("Unknown"));
    }

    [Test]
    public void When_ComposingLensWithPrism_Should_ReplaceEvenIfInnerPrismDoesNotMatch()
    {
        var person = new Person("123", 30, null);
        var unmatched = person with { Name = "unknown" };
        var number = Person.Lens.Name.Compose(IntegerPrism);

        Assert.Multiple(() =>
        {
            Assert.That(number.Get(person), Is.EqualTo(Just(123)));
            Assert.That(number.Get(unmatched).IsNothing, Is.True);
            Assert.That(number.Set(person, 456), Is.EqualTo(person with { Name = "456" }));
            Assert.That(number.Set(unmatched, 456), Is.EqualTo(person with { Name = "456" }));
        });
    }

    [Test]
    public void When_ComposingLensWithPrismAndDefault_Should_ReadDefaultOnInnerMismatch()
    {
        var person = new Person("unknown", 30, null);
        var number = Person.Lens.Name.Compose(IntegerPrism, defaultValue: -1);

        Assert.Multiple(() =>
        {
            Assert.That(number.Get(person), Is.EqualTo(-1));
            Assert.That(number.Set(person, 456), Is.EqualTo(person with { Name = "456" }));
        });
    }

    [Test]
    public void When_ComposingLensWithMaybeSourceOptional_Should_WriteBackJust()
    {
        var person = new Person("123", 30, null);
        var number = Person.Lens.Name.Compose(MaybeTextInteger);

        Assert.Multiple(() =>
        {
            Assert.That(number.Get(person), Is.EqualTo(Just(123)));
            Assert.That(number.Set(person, 654), Is.EqualTo(person with { Name = "654" }));
        });
    }

    [Test]
    public void When_ComposingOptionalWithLens_Should_PreserveSourceWithoutMiddleValue()
    {
        var missing = new Person("Alice", 30, null);
        var present = missing with { Address = new Address("Main", "Seoul") };
        var streetLens = Lens<Address, string>.Of(
            getter: address => address.Street,
            setter: (address, street) => address with { Street = street }
        );
        var street = AddressOptional.Compose(streetLens);

        Assert.Multiple(() =>
        {
            Assert.That(street.Get(present), Is.EqualTo(Just("Main")));
            Assert.That(street.Get(missing).IsNothing, Is.True);
            Assert.That(street.Set(present, "Oak"), Is.EqualTo(present with { Address = new Address("Oak", "Seoul") }));
            Assert.That(street.Set(missing, "Oak"), Is.SameAs(missing));
        });
    }

    [Test]
    public void When_ComposingOptionalWithPrismAndDefault_Should_WriteOnlyWhenOuterValueExists()
    {
        var nameOptional = Optional<Person, string>.Of(
            optionalGetter: person => person.Name is { } name ? Just(name) : Nothing<string>(),
            setter: (person, name) => person with { Name = name }
        );
        var matched = new Person("123", 30, null);
        var unmatched = matched with { Name = "NaN" };
        var missing = matched with { Name = null! };
        var number = nameOptional.Compose(IntegerPrism, defaultValue: -1);

        Assert.Multiple(() =>
        {
            Assert.That(number.Get(matched), Is.EqualTo(123));
            Assert.That(number.Get(unmatched), Is.EqualTo(-1));
            Assert.That(number.Get(missing), Is.EqualTo(-1));
            Assert.That(number.Set(matched, 777), Is.EqualTo(matched with { Name = "777" }));
            Assert.That(number.Set(unmatched, 777), Is.EqualTo(unmatched with { Name = "777" }));
            Assert.That(number.Set(missing, 777), Is.SameAs(missing));
        });
    }

    [Test]
    public void When_ComposingOptionalWithIso_Should_ConstructOnlyFromPresentOuterValue()
    {
        var missing = new Person("Alice", 30, null);
        var present = missing with { Address = new Address("Main", "Seoul") };
        var streetIso = Iso<Address, string>.Of(
            getter: address => address.Street,
            constructor: street => new Address(street, "Constructed")
        );
        var street = AddressOptional.Compose(streetIso);

        Assert.Multiple(() =>
        {
            Assert.That(street.Get(present), Is.EqualTo(Just("Main")));
            Assert.That(street.Get(missing).IsNothing, Is.True);
            Assert.That(street.Set(present, "Pine").Address, Is.EqualTo(new Address("Pine", "Constructed")));
            Assert.That(street.Set(missing, "Pine"), Is.SameAs(missing));
        });
    }

    [Test]
    public void When_ComposingOptionalWithIsoAndDefault_Should_UseMiddleDefaultOnlyForRead()
    {
        var missing = new Person("Alice", 30, null);
        var present = missing with { Address = new Address("Main", "Seoul") };
        var streetIso = Iso<Address, string>.Of(
            getter: address => address.Street,
            constructor: street => new Address(street, "Constructed")
        );
        var street = AddressOptional.Compose(streetIso, new Address("Default", "City"));

        Assert.Multiple(() =>
        {
            Assert.That(street.Get(missing), Is.EqualTo("Default"));
            Assert.That(street.Set(present, "Birch").Address, Is.EqualTo(new Address("Birch", "Constructed")));
            Assert.That(street.Set(missing, "Birch"), Is.SameAs(missing));
        });
    }

    [Test]
    public void When_ComposingPrismWithLens_Should_PreserveAnUnmatchedSource()
    {
        var number = Lens<int, int>.Of(getter: value => value, setter: (_, value) => value);
        var composed = IntegerPrism.Compose(number);

        Assert.Multiple(() =>
        {
            Assert.That(composed.Get("123"), Is.EqualTo(Just(123)));
            Assert.That(composed.Set("123", 456), Is.EqualTo("456"));
            Assert.That(composed.Set("unknown", 456), Is.EqualTo("unknown"));
        });
    }

    [Test]
    public void When_ComposingPrismWithLensAndDefault_Should_UseMiddleDefaultForWrite()
    {
        var sign = Lens<int, bool>.Of(
            getter: value => value > 0,
            setter: (value, positive) => positive ? Math.Abs(value) : -Math.Abs(value)
        );
        var composed = IntegerPrism.Compose(sign, defaultValue: 1);

        Assert.Multiple(() =>
        {
            Assert.That(composed.Get("123"), Is.True);
            Assert.That(composed.Get("unknown"), Is.True);
            Assert.That(composed.Set("unknown", false), Is.EqualTo("-1"));
        });
    }

    [Test]
    public void When_ComposingPrismWithIso_Should_PreserveOptionalReadAndComposeConstructors()
    {
        var composed = IntegerPrism.Compose(IntegerTextIso);

        Assert.Multiple(() =>
        {
            Assert.That(composed.Get("123"), Is.EqualTo(Just("123")));
            Assert.That(composed.Get("unknown").IsNothing, Is.True);
            Assert.That(composed.Construct("456"), Is.EqualTo("456"));
        });
    }

    [Test]
    public void When_ComposingSetterWithIso_Should_ConstructTheValuePassedToSetter()
    {
        var person = new Person("Alice", 30, null);
        var textIso = Iso<string, int>.Of(getter: int.Parse, constructor: value => value.ToString());
        var setter = Person.Lens.Name.ToSetter().Compose(textIso);

        Assert.That(setter.Set(person, 789), Is.EqualTo(person with { Name = "789" }));
    }

    [Test]
    public void When_ComposingConstructorWithPrism_Should_ComposeConstructors()
    {
        var constructor = Constructor<Person, string>.Of(name => new Person(name, 30, null));
        var composed = constructor.Compose(IntegerPrism);

        Assert.That(composed.Construct(321), Is.EqualTo(new Person("321", 30, null)));
    }

    [Test]
    public void When_ComposingGettersWithOptionalReadsAndDefault_Should_UseDefaultOnMissingRead()
    {
        var person = new Person("123", 30, new Address("Main", "Seoul"));
        var address = Getter<Person, Address>.Of(person => person.Address!);
        var city = Optional<Address, string>.Of(
            optionalGetter: value => string.IsNullOrEmpty(value.City) ? Nothing<string>() : Just(value.City),
            setter: (value, text) => value with { City = text }
        );
        Getter<Person, string> cityGetter = address.Compose(city, defaultValue: "Unknown");
        Getter<Person, int> numberGetter = Person.Lens.Name.ToGetter().Compose(IntegerPrism, defaultValue: -1);

        Assert.Multiple(() =>
        {
            Assert.That(cityGetter.Get(person), Is.EqualTo("Seoul"));
            Assert.That(cityGetter.Get(person with { Address = new Address("Main", "") }), Is.EqualTo("Unknown"));
            Assert.That(numberGetter.Get(person), Is.EqualTo(123));
            Assert.That(numberGetter.Get(person with { Name = "NaN" }), Is.EqualTo(-1));
        });
    }

    [Test]
    public void When_ComposingOptionalGetterWithLensOrOptional_Should_ReadDefaultWhenOuterValueIsMissing()
    {
        var person = new Person("Alice", 30, new Address("Main", "Seoul"));
        var missing = person with { Address = null };
        var outer = AddressOptional.ToOptionalGetter();
        var streetLens = Lens<Address, string>.Of(
            getter: address => address.Street,
            setter: (address, street) => address with { Street = street }
        );
        var cityOptional = Optional<Address, string>.Of(
            optionalGetter: address => string.IsNullOrEmpty(address.City) ? Nothing<string>() : Just(address.City),
            setter: (address, city) => address with { City = city }
        );
        Getter<Person, string> street = outer.Compose(streetLens, defaultValue: "Unknown");
        Getter<Person, string> city = outer.Compose(cityOptional, defaultValue: "Unknown");

        Assert.Multiple(() =>
        {
            Assert.That(street.Get(person), Is.EqualTo("Main"));
            Assert.That(street.Get(missing), Is.EqualTo("Unknown"));
            Assert.That(city.Get(person), Is.EqualTo("Seoul"));
            Assert.That(city.Get(missing), Is.EqualTo("Unknown"));
        });
    }

    [Test]
    public void When_ComposingOptionalGetterWithPrismOrIso_Should_ReadDefaultWhenEitherReadIsMissing()
    {
        var person = new Person("123", 30, null);
        var name = OptionalGetter<Person, string>.Of(
            optionalGetter: source => source.Name is { } value ? Just(value) : Nothing<string>()
        );
        var lengthIso = Iso<string, int>.Of(getter: text => text.Length, constructor: length => new string('x', length));
        Getter<Person, int> number = name.Compose(IntegerPrism, defaultValue: -1);
        Getter<Person, int> length = name.Compose(lengthIso, defaultValue: -1);

        Assert.Multiple(() =>
        {
            Assert.That(number.Get(person), Is.EqualTo(123));
            Assert.That(number.Get(person with { Name = "NaN" }), Is.EqualTo(-1));
            Assert.That(number.Get(person with { Name = null! }), Is.EqualTo(-1));
            Assert.That(length.Get(person), Is.EqualTo(3));
            Assert.That(length.Get(person with { Name = null! }), Is.EqualTo(-1));
        });
    }

    [Test]
    public void When_ComposingGettersWithMaybeSourceOptional_Should_ReadDefaultOnMissingValue()
    {
        var getter = Getter<string, string>.Of(getter: text => text);
        var optionalGetter = OptionalGetter<string, string>.Of(
            optionalGetter: text => text.Length == 0 ? Nothing<string>() : Just(text)
        );

        Getter<string, int> fromGetter = getter.Compose(MaybeTextInteger, defaultValue: -1);
        Getter<string, int> fromOptionalGetter = optionalGetter.Compose(MaybeTextInteger, defaultValue: -1);

        Assert.Multiple(() =>
        {
            Assert.That(fromGetter.Get("123"), Is.EqualTo(123));
            Assert.That(fromGetter.Get("NaN"), Is.EqualTo(-1));
            Assert.That(fromOptionalGetter.Get("123"), Is.EqualTo(123));
            Assert.That(fromOptionalGetter.Get(""), Is.EqualTo(-1));
        });
    }

    private static IEnumerable<TestCaseData> MaybeSourceWritableCompositions
    {
        get
        {
            var lens = Lens<string, string>.Of(getter: text => text, setter: (_, text) => text);
            yield return new TestCaseData(lens.Compose(MaybeTextInteger, defaultValue: -1), "NaN")
                .SetArgDisplayNames("Lens");

            var iso = Iso<string, string>.Of(getter: text => text, constructor: text => text);
            yield return new TestCaseData(iso.Compose(MaybeTextInteger, defaultValue: -1), "NaN")
                .SetArgDisplayNames("Iso");

            var optional = Optional<string, string>.Of(
                optionalGetter: text => text.Length == 0 ? Nothing<string>() : Just(text),
                setter: (_, text) => text
            );
            yield return new TestCaseData(optional.Compose(MaybeTextInteger, defaultValue: -1), "")
                .SetArgDisplayNames("Optional");
        }
    }

    [TestCaseSource(nameof(MaybeSourceWritableCompositions))]
    public void When_ComposingWritableOpticWithMaybeSourceOptional_Should_AllowWritingWithoutExistingValue(
        Lens<string, int> lens,
        string missing
    )
    {
        Assert.Multiple(() =>
        {
            Assert.That(lens.Get("123"), Is.EqualTo(123));
            Assert.That(lens.Get(missing), Is.EqualTo(-1));
            Assert.That(lens.Set(missing, 456), Is.EqualTo("456"));
        });
    }

    [Test]
    public void When_MaybeSourceReceiverReturnsNothingFromSetter_Should_PreserveOriginal()
    {
        var outer = Optional<Maybe<string>, int>.Of(
            optionalGetter: source => source.IsJust ? IntegerPrism.Get(source.Value) : Nothing<int>(),
            setter: (_, value) => value < 0 ? Nothing<string>() : Just(value.ToString())
        );
        var inner = Lens<int, int>.Of(getter: value => value, setter: (_, value) => value);
        var composed = outer.Compose(inner, defaultValue: 0);

        Assert.Multiple(() =>
        {
            Assert.That(composed.Get("123"), Is.EqualTo(123));
            Assert.That(composed.Get("NaN"), Is.Zero);
            Assert.That(composed.Set("123", -5), Is.EqualTo("123"));
        });
    }

    [Test]
    public void When_ComposingMaybeSourceReceiverWithIso_Should_WriteBackJust()
    {
        var composed = MaybeTextInteger.Compose(IntegerTextIso, defaultValue: -1);

        Assert.Multiple(() =>
        {
            Assert.That(composed.Get("123"), Is.EqualTo("123"));
            Assert.That(composed.Get("NaN"), Is.EqualTo("-1"));
            Assert.That(composed.Set("123", "456"), Is.EqualTo("456"));
        });
    }

    [TestCase("456", "456")]
    [TestCase("oops", "NaN")]
    public void When_ComposingPrismWithMaybeSourceOptional_Should_WriteOnlyWhenInnerSetterReturnsJust(
        string value,
        string expected
    )
    {
        var inner = Optional<Maybe<int>, string>.Of(
            optionalGetter: source => source.IsJust ? Just(source.Value.ToString()) : Nothing<string>(),
            setter: (_, text) => IntegerPrism.Get(text)
        );
        var composed = IntegerPrism.Compose(inner, defaultValue: "missing");

        Assert.Multiple(() =>
        {
            Assert.That(composed.Get("123"), Is.EqualTo("123"));
            Assert.That(composed.Get("NaN"), Is.EqualTo("missing"));
            Assert.That(composed.Set("NaN", value), Is.EqualTo(expected));
        });
    }
}
