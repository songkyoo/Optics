using System.Collections.Immutable;
using Macaron.Functional;

using static Macaron.Functional.Maybe;

namespace Macaron.Optics.Tests;

[TestFixture]
public partial class LensTests
{
    public partial record Person(string Name, int Age, Address? Address)
    {
        [LensOf]
        public static partial class Lens;
    }

    public partial record Address(string Street, string City)
    {
        [OptionalOf]
        public static partial class Optional;
    }

    public partial record struct Point(int X, int Y)
    {
        [LensOf]
        public static partial class Lens;
    }

    private sealed record CollectionSource<TCollection>(TCollection Items);

    private static readonly Optional<Person, Address> AddressOptional = Optional<Person, Address>.Of(
        optionalGetter: person => person.Address is { } address ? Just(address) : Nothing<Address>(),
        setter: (person, address) => person with { Address = address }
    );


    private static IEnumerable<TestCaseData> GeneratedPersonLenses
    {
        get
        {
            yield return new TestCaseData(Person.Lens.Name, Person.Lens.Age)
                .SetArgDisplayNames("LensOf attribute");

            var fluent = Lens.Of<Person>();
            yield return new TestCaseData(fluent.Name(), fluent.Age())
                .SetArgDisplayNames("Lens.Of");
        }
    }

    [TestCaseSource(nameof(GeneratedPersonLenses))]
    public void When_UsingGeneratedPersonLenses_Should_GetAndSetOnlySelectedMember(
        Lens<Person, string> name,
        Lens<Person, int> age
    )
    {
        var person = new Person("Alice", 30, new Address("Main", "Seoul"));

        var updatedName = name.Set(person, "Bob");
        var updatedAge = age.Set(updatedName, 35);

        Assert.Multiple(() =>
        {
            Assert.That(name.Get(person), Is.EqualTo("Alice"));
            Assert.That(age.Get(person), Is.EqualTo(30));
            Assert.That(updatedName, Is.EqualTo(person with { Name = "Bob" }));
            Assert.That(updatedAge, Is.EqualTo(person with { Name = "Bob", Age = 35 }));
        });
    }

    [Test]
    public void When_UsingNullableLens_Should_HandleMaybeCorrectly()
    {
        var personWithoutAddress = new Person(Name: "Alice", Age: 30, Address: null);
        var personWithAddress = new Person(
            Name: "Bob",
            Age: 35,
            Address: new Address(Street: "123 Main St", City: "Anytown")
        );

        Assert.Multiple(() =>
        {
            var addressMaybe1 = Person.Lens.Address.Get(personWithoutAddress);
            var addressMaybe2 = Person.Lens.Address.Get(personWithAddress);

            Assert.That(addressMaybe1.IsNothing, Is.True);
            Assert.That(addressMaybe2.IsJust, Is.True);
            Assert.That(addressMaybe2.Value, Is.EqualTo(new Address("123 Main St", "Anytown")));
        });

        Assert.Multiple(() =>
        {
            var newAddress = new Address("456 Oak Ave", "Springfield");
            var updatedPerson1 = Person.Lens.Address.Set(personWithoutAddress, Just(newAddress));
            var updatedPerson2 = Person.Lens.Address.Set(personWithAddress, Nothing<Address>());

            Assert.That(updatedPerson1.Address, Is.EqualTo(newAddress));
            Assert.That(updatedPerson2.Address, Is.Null);
        });
    }

    [Test]
    public void When_UsingRecordStructLenses_Should_WorkCorrectly()
    {
        var point = new Point(10, 20);

        Assert.Multiple(() =>
        {
            var x = Point.Lens.X.Get(point);
            var y = Point.Lens.Y.Get(point);

            Assert.That(x, Is.EqualTo(10));
            Assert.That(y, Is.EqualTo(20));
        });

        Assert.Multiple(() =>
        {
            var updatedPoint = Point.Lens.X.Set(point, 100);
            var finalPoint = Point.Lens.Y.Set(updatedPoint, 200);

            Assert.That(finalPoint.X, Is.EqualTo(100));
            Assert.That(finalPoint.Y, Is.EqualTo(200));
        });
    }

    [Test]
    public void When_SettingExistingImmutableDictionaryKey_Should_UpdateOnlyThatEntry()
    {
        var dictionary = ImmutableDictionary<string, int>.Empty.Add("a", 1).Add("b", 2);
        var lens = Lens<ImmutableDictionary<string, int>, ImmutableDictionary<string, int>>.Of(
            getter: value => value,
            setter: (_, value) => value
        );
        var key = lens.Key("a");

        var originalValue = key.Get(dictionary);
        var updated = key.Set(dictionary, 10);

        Assert.Multiple(() =>
        {
            Assert.That(originalValue, Is.EqualTo(Just(1)));
            Assert.That(updated, Is.EquivalentTo(dictionary.SetItem("a", 10)));
        });
    }

    [Test]
    public void When_SettingMissingImmutableDictionaryKey_Should_InsertEntry()
    {
        var dictionary = ImmutableSortedDictionary<string, int>.Empty.Add("a", 1);
        var lens = Lens<ImmutableSortedDictionary<string, int>, ImmutableSortedDictionary<string, int>>.Of(
            getter: value => value,
            setter: (_, value) => value
        );
        var key = lens.Key("b");

        var originalValue = key.Get(dictionary);
        var updated = key.Set(dictionary, 2);

        Assert.Multiple(() =>
        {
            Assert.That(originalValue.IsNothing, Is.True);
            Assert.That(updated, Is.EquivalentTo(dictionary.Add("b", 2)));
        });
    }

    [Test]
    public void When_SettingValidImmutableListIndex_Should_ReplaceOnlyThatItem()
    {
        var list = ImmutableList.Create("first", "second");
        var lens = Lens<ImmutableList<string>, ImmutableList<string>>.Of(
            getter: value => value,
            setter: (_, value) => value
        );
        var index = lens.Index(0);

        var originalValue = index.Get(list);
        var updated = index.Set(list, "updated");

        Assert.Multiple(() =>
        {
            Assert.That(originalValue, Is.EqualTo(Just("first")));
            Assert.That(updated, Is.EqualTo(new[] { "updated", "second" }));
        });
    }

    [TestCase(-1)]
    [TestCase(2)]
    public void When_ImmutableListIndexIsOutOfRange_Should_ReturnNothingAndPreserveSource(int index)
    {
        var source = new CollectionSource<ImmutableList<string>>(ImmutableList.Create("first", "second"));
        var lens = Lens<CollectionSource<ImmutableList<string>>, ImmutableList<string>>.Of(
            getter: original => original.Items,
            setter: (_, _) => throw new AssertionException("The outer setter was called for an invalid index.")
        );
        var item = lens.Index(index);

        var originalValue = item.Get(source);
        var updated = item.Set(source, "updated");

        Assert.Multiple(() =>
        {
            Assert.That(originalValue.IsNothing, Is.True);
            Assert.That(updated, Is.SameAs(source));
        });
    }

    [TestCase(-1)]
    [TestCase(2)]
    public void When_ImmutableArrayIndexIsOutOfRange_Should_ReturnNothingAndPreserveSource(int index)
    {
        var source = new CollectionSource<ImmutableArray<string>>(ImmutableArray.Create("first", "second"));
        var lens = Lens<CollectionSource<ImmutableArray<string>>, ImmutableArray<string>>.Of(
            getter: original => original.Items,
            setter: (_, _) => throw new AssertionException("The outer setter was called for an invalid index.")
        );
        var item = lens.Index(index);

        var originalValue = item.Get(source);
        var updated = item.Set(source, "updated");

        Assert.Multiple(() =>
        {
            Assert.That(originalValue.IsNothing, Is.True);
            Assert.That(updated, Is.SameAs(source));
        });
    }

    [Test]
    public void When_ImmutableListIndexOrThrowIsInRange_Should_ReadAndReplaceThatItem()
    {
        var source = new CollectionSource<ImmutableList<string>>(ImmutableList.Create("first", "second"));
        var lens = Lens<CollectionSource<ImmutableList<string>>, ImmutableList<string>>.Of(
            getter: original => original.Items,
            setter: (original, items) => original with { Items = items }
        );
        var item = lens.IndexOrThrow(1);

        var originalValue = item.Get(source);
        var updated = item.Set(source, "updated");

        Assert.Multiple(() =>
        {
            Assert.That(originalValue, Is.EqualTo("second"));
            Assert.That(updated.Items, Is.EqualTo(new[] { "first", "updated" }));
        });
    }

    [Test]
    public void When_ImmutableArrayIndexOrThrowIsInRange_Should_ReadAndReplaceThatItem()
    {
        var source = new CollectionSource<ImmutableArray<string>>(ImmutableArray.Create("first", "second"));
        var lens = Lens<CollectionSource<ImmutableArray<string>>, ImmutableArray<string>>.Of(
            getter: original => original.Items,
            setter: (original, items) => original with { Items = items }
        );
        var item = lens.IndexOrThrow(1);

        var originalValue = item.Get(source);
        var updated = item.Set(source, "updated");

        Assert.Multiple(() =>
        {
            Assert.That(originalValue, Is.EqualTo("second"));
            Assert.That(updated.Items, Is.EqualTo(new[] { "first", "updated" }));
        });
    }

    [TestCase(-1)]
    [TestCase(2)]
    public void When_ImmutableListIndexOrThrowIsOutOfRange_Should_ThrowOnReadAndWrite(int index)
    {
        var source = new CollectionSource<ImmutableList<string>>(ImmutableList.Create("first", "second"));
        var lens = Lens<CollectionSource<ImmutableList<string>>, ImmutableList<string>>.Of(
            getter: original => original.Items,
            setter: (_, _) => throw new AssertionException("The outer setter was called for an invalid index.")
        );
        var item = lens.IndexOrThrow(index);

        Assert.Multiple(() =>
        {
            Assert.That(() => item.Get(source), Throws.TypeOf<ArgumentOutOfRangeException>());
            Assert.That(() => item.Set(source, "updated"), Throws.TypeOf<ArgumentOutOfRangeException>());
        });
    }

    [TestCase(-1)]
    [TestCase(2)]
    public void When_ImmutableArrayIndexOrThrowIsOutOfRange_Should_ThrowOnReadAndWrite(int index)
    {
        var source = new CollectionSource<ImmutableArray<string>>(ImmutableArray.Create("first", "second"));
        var lens = Lens<CollectionSource<ImmutableArray<string>>, ImmutableArray<string>>.Of(
            getter: original => original.Items,
            setter: (_, _) => throw new AssertionException("The outer setter was called for an invalid index.")
        );
        var item = lens.IndexOrThrow(index);

        Assert.Multiple(() =>
        {
            Assert.That(() => item.Get(source), Throws.TypeOf<IndexOutOfRangeException>());
            Assert.That(() => item.Set(source, "updated"), Throws.TypeOf<ArgumentOutOfRangeException>());
        });
    }
}
