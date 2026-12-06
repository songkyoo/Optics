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
    public void When_UsingLensModify_Should_ApplyFunction()
    {
        var person = new Person(Name: "alice", Age: 30, Address: null);

        Assert.Multiple(() =>
        {
            var updatedPerson = Person.Lens.Name.Modify(person, name => name.ToUpper());

            Assert.That(updatedPerson.Name, Is.EqualTo("ALICE"));
            Assert.That(updatedPerson.Age, Is.EqualTo(30));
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
    public void When_ImmutableArrayIndexIsOutOfRange_Should_ReturnNothingAndPreserveSource(int index)
    {
        var array = ImmutableArray.Create("first", "second");
        var lens = Lens<ImmutableArray<string>, ImmutableArray<string>>.Of(
            getter: value => value,
            setter: (_, value) => value
        );
        var item = lens.Index(index);

        var originalValue = item.Get(array);
        var updated = item.Set(array, "updated");

        Assert.Multiple(() =>
        {
            Assert.That(originalValue.IsNothing, Is.True);
            Assert.That(updated.Equals(array), Is.True);
        });
    }

    [Test]
    public void When_ModifyingMissingOptionalValue_Should_SkipModifierAndSetter()
    {
        var person = new Person("Alice", 30, null);
        var address = new Address("Main", "Seoul");
        var modifierCalls = 0;

        var result = AddressOptional.Modify(person, _ =>
        {
            modifierCalls++;
            return Just(address);
        });

        Assert.Multiple(() =>
        {
            Assert.That(modifierCalls, Is.Zero);
            Assert.That(result, Is.SameAs(person));
        });
    }

    [Test]
    public void When_OptionalModifierReturnsNothing_Should_PreserveSource()
    {
        var person = new Person("Alice", 30, new Address("Main", "Seoul"));

        var result = AddressOptional.Modify(person, (_, _) => Nothing<Address>());

        Assert.That(result, Is.SameAs(person));
    }

    [Test]
    public void When_OptionalModifierReturnsJust_Should_SetModifiedValue()
    {
        var person = new Person("Alice", 30, new Address("Main", "Seoul"));

        var result = AddressOptional.Modify(person, address => Just(address with { Street = "Oak" }));

        Assert.That(result, Is.EqualTo(person with { Address = new Address("Oak", "Seoul") }));
    }
}
