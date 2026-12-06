using Macaron.Functional;

using static Macaron.Functional.Maybe;

namespace Macaron.Optics.Tests;

public partial class LensTests
{
    [Test]
    public void When_ConvertingLensToGetter_Should_PreserveRead()
    {
        var person = new Person("Alice", 30, null);
        var getter = Person.Lens.Name.ToGetter();

        Assert.That(getter.Get(person), Is.EqualTo("Alice"));
    }

    [Test]
    public void When_ConvertingLensToSetter_Should_PreserveWrite()
    {
        var person = new Person("Alice", 30, null);
        var setter = Person.Lens.Name.ToSetter();

        Assert.That(setter.Set(person, "Bob"), Is.EqualTo(person with { Name = "Bob" }));
    }

    [Test]
    public void When_ConvertingLensToOptional_Should_WrapReadAndPreserveWrite()
    {
        var person = new Person("Alice", 30, null);
        var optional = Person.Lens.Name.ToOptional();

        Assert.Multiple(() =>
        {
            Assert.That(optional.Get(person), Is.EqualTo(Just("Alice")));
            Assert.That(optional.Set(person, "Bob"), Is.EqualTo(person with { Name = "Bob" }));
        });
    }

    [Test]
    public void When_ConvertingLensToConstructingOptics_Should_UseSuppliedConstructor()
    {
        var person = new Person("Alice", 30, null);
        var constructor = Constructor<Person, string>.Of(name => new Person(name, 0, null));
        var prism = Person.Lens.Name.ToPrism(constructor);
        var iso = Person.Lens.Name.ToIso(name => constructor.Construct(name));
        var constructed = new Person("Bob", 0, null);

        Assert.Multiple(() =>
        {
            Assert.That(prism.Get(person), Is.EqualTo(Just("Alice")));
            Assert.That(prism.Construct("Bob"), Is.EqualTo(constructed));
            Assert.That(iso.Get(person), Is.EqualTo("Alice"));
            Assert.That(iso.Construct("Bob"), Is.EqualTo(constructed));
        });
    }

    [Test]
    public void When_ConvertingOptionalToConstructingOptics_Should_PreserveMissingReadOrUseDefault()
    {
        var missing = new Person("Alice", 30, null);
        var address = new Address("Main", "Seoul");
        var present = missing with { Address = address };
        var constructor = Constructor<Person, Address>.Of(value => new Person("Bob", 0, value));
        var fallback = new Address("Unknown", "Unknown");
        var prism = AddressOptional.ToPrism(constructor);
        var iso = AddressOptional.ToIso(value => constructor.Construct(value), defaultValue: fallback);
        var constructed = new Person("Bob", 0, address);

        Assert.Multiple(() =>
        {
            Assert.That(prism.Get(present), Is.EqualTo(Just(address)));
            Assert.That(prism.Get(missing).IsNothing, Is.True);
            Assert.That(prism.Construct(address), Is.EqualTo(constructed));
            Assert.That(iso.Get(present), Is.EqualTo(address));
            Assert.That(iso.Get(missing), Is.EqualTo(fallback));
            Assert.That(iso.Construct(address), Is.EqualTo(constructed));
        });
    }

    [Test]
    public void When_ConvertingOptionalToLens_Should_KeepSetterThatCanWriteMissingValue()
    {
        var person = new Person("Alice", 30, null);
        var address = new Address("Main", "Seoul");
        var fallback = new Address("Unknown", "Unknown");
        var lens = AddressOptional.ToLens(defaultValue: fallback);

        Assert.Multiple(() =>
        {
            Assert.That(lens.Get(person), Is.EqualTo(fallback));
            Assert.That(lens.Set(person, address), Is.EqualTo(person with { Address = address }));
        });
    }

    [Test]
    public void When_ConvertingPrismThroughIso_Should_AllowReplacingAnUnmatchedSource()
    {
        var prism = Prism<int?, int>.Of(
            optionalGetter: source => source is { } value ? Just(value) : Nothing<int>(),
            constructor: value => value
        );
        var lens = prism.ToIso(defaultValue: -1).ToLens();

        Assert.Multiple(() =>
        {
            Assert.That(lens.Get(null), Is.EqualTo(-1));
            Assert.That(lens.Set(null, 42), Is.EqualTo(42));
        });
    }

    [Test]
    public void When_ConvertingPrismToOptionalOrSetter_Should_ConstructOnlyForMatchingSources()
    {
        var constructCalls = 0;
        var prism = Prism<int?, int>.Of(
            optionalGetter: source => source is { } value ? Just(value) : Nothing<int>(),
            constructor: value =>
            {
                constructCalls++;
                return value;
            }
        );
        var optional = prism.ToOptional();
        var setter = prism.ToSetter();

        Assert.Multiple(() =>
        {
            Assert.That(optional.Get(123), Is.EqualTo(Just(123)));
            Assert.That(optional.Get(null).IsNothing, Is.True);
            Assert.That(optional.Set(null, 42), Is.Null);
            Assert.That(setter.Set(null, 42), Is.Null);
            Assert.That(constructCalls, Is.Zero);

            Assert.That(optional.Set(123, 42), Is.EqualTo(42));
            Assert.That(setter.Set(123, 42), Is.EqualTo(42));
            Assert.That(constructCalls, Is.EqualTo(2));
        });
    }

    [Test]
    public void When_ConvertingPrismToLens_Should_UseDefaultOnlyForMissingReads()
    {
        var prism = Prism<int?, int>.Of(
            optionalGetter: source => source is { } value ? Just(value) : Nothing<int>(),
            constructor: value => value
        );
        var fallbackCalls = 0;
        Func<int?, int> getDefaultFromSource = source =>
        {
            fallbackCalls++;
            return source.GetValueOrDefault(-1);
        };
        Func<int> getDefault = () =>
        {
            fallbackCalls++;
            return -2;
        };

        (Lens<int?, int> Lens, int DefaultValue)[] conversions =
        [
            (prism.ToLens(getDefaultFromSource), -1),
            (prism.ToLens(getDefault), -2),
            (prism.ToLens(defaultValue: -3), -3),
        ];

        Assert.Multiple(() =>
        {
            Assert.That(fallbackCalls, Is.Zero);

            foreach (var (lens, defaultValue) in conversions)
            {
                var previousFallbackCalls = fallbackCalls;

                Assert.That(lens.Get(123), Is.EqualTo(123));
                Assert.That(lens.Set(123, 42), Is.EqualTo(42));
                Assert.That(lens.Set(null, 42), Is.Null);
                Assert.That(fallbackCalls, Is.EqualTo(previousFallbackCalls));
                Assert.That(lens.Get(null), Is.EqualTo(defaultValue));
            }
        });
    }

    [Test]
    public void When_ConvertingIsoToWritableOptics_Should_ReadWithGetterAndReplaceWithConstructor()
    {
        var source = new Person("Alice", 30, null);
        var getCalls = 0;
        var iso = Iso<Person, string>.Of(
            getter: person =>
            {
                getCalls++;
                return person.Name;
            },
            constructor: name => new Person(name, 0, null)
        );
        var setter = iso.ToSetter();
        var optional = iso.ToOptional();
        var lens = iso.ToLens();
        var replacement = new Person("Bob", 0, null);

        Assert.Multiple(() =>
        {
            Assert.That(setter.Set(source, "Bob"), Is.EqualTo(replacement));
            Assert.That(optional.Set(source, "Bob"), Is.EqualTo(replacement));
            Assert.That(lens.Set(source, "Bob"), Is.EqualTo(replacement));
            Assert.That(getCalls, Is.Zero);

            var optionalValue = optional.Get(source);
            Assert.That(optionalValue.IsJust, Is.True);
            Assert.That(optionalValue.Value, Is.EqualTo("Alice"));
            Assert.That(lens.Get(source), Is.EqualTo("Alice"));
        });
    }

    [Test]
    public void When_ConvertingConstructorToSetter_Should_ReplaceSourceWithConstructedValue()
    {
        var constructor = Constructor<Person, string>.Of(name => new Person(name, 0, null));
        var setter = constructor.ToSetter();

        var result = setter.Set(new Person("Alice", 30, null), "Bob");

        Assert.That(result, Is.EqualTo(new Person("Bob", 0, null)));
    }

    [Test]
    public void When_ConvertingSetterWithOptionalGetter_Should_UseDefaultOnlyForMissingReads()
    {
        var missing = new Person("Alice", 0, null);
        var present = missing with { Age = 30 };
        var updated = missing with { Age = 40 };
        var setter = Setter<Person, int>.Of((person, age) => person with { Age = age });
        Func<Person, Maybe<int>> getAge = person => person.Age > 0 ? Just(person.Age) : Nothing<int>();
        var optionalGetter = OptionalGetter<Person, int>.Of(getAge);
        var fallbackCalls = 0;
        Func<Person, int> getDefaultFromPerson = person =>
        {
            fallbackCalls++;
            return person.Name.Length;
        };
        Func<int> getDefault = () =>
        {
            fallbackCalls++;
            return 5;
        };

        Lens<Person, int>[] lenses =
        [
            setter.ToLens(getAge, getDefaultFromPerson),
            setter.ToLens(getAge, getDefault),
            setter.ToLens(getAge, defaultValue: 5),
            setter.ToLens(optionalGetter, getDefaultFromPerson),
            setter.ToLens(optionalGetter, getDefault),
            setter.ToLens(optionalGetter, defaultValue: 5),
        ];

        Assert.Multiple(() =>
        {
            Assert.That(fallbackCalls, Is.Zero);

            foreach (var lens in lenses)
            {
                var previousFallbackCalls = fallbackCalls;

                Assert.That(lens.Get(present), Is.EqualTo(30));
                Assert.That(lens.Set(missing, 40), Is.EqualTo(updated));
                Assert.That(fallbackCalls, Is.EqualTo(previousFallbackCalls));
                Assert.That(lens.Get(missing), Is.EqualTo(5));
            }
        });
    }

    [Test]
    public void When_ConvertingConstructorWithOptionalGetter_Should_UseDefaultOnlyForMissingReads()
    {
        var missing = new Person("Alice", 0, null);
        var present = missing with { Age = 30 };
        var constructed = new Person("Bob", 40, null);
        var constructor = Constructor<Person, int>.Of(age => new Person("Bob", age, null));
        Func<Person, Maybe<int>> getAge = person => person.Age > 0 ? Just(person.Age) : Nothing<int>();
        var optionalGetter = OptionalGetter<Person, int>.Of(getAge);
        var fallbackCalls = 0;
        Func<Person, int> getDefaultFromPerson = person =>
        {
            fallbackCalls++;
            return person.Name.Length;
        };
        Func<int> getDefault = () =>
        {
            fallbackCalls++;
            return 5;
        };

        Iso<Person, int>[] isos =
        [
            constructor.ToIso(getAge, getDefaultFromPerson),
            constructor.ToIso(getAge, getDefault),
            constructor.ToIso(getAge, defaultValue: 5),
            constructor.ToIso(optionalGetter, getDefaultFromPerson),
            constructor.ToIso(optionalGetter, getDefault),
            constructor.ToIso(optionalGetter, defaultValue: 5),
        ];

        Assert.Multiple(() =>
        {
            Assert.That(fallbackCalls, Is.Zero);

            foreach (var iso in isos)
            {
                var previousFallbackCalls = fallbackCalls;

                Assert.That(iso.Get(present), Is.EqualTo(30));
                Assert.That(iso.Construct(40), Is.EqualTo(constructed));
                Assert.That(fallbackCalls, Is.EqualTo(previousFallbackCalls));
                Assert.That(iso.Get(missing), Is.EqualTo(5));
            }
        });
    }
}
