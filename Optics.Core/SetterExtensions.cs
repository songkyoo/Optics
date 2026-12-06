using Macaron.Functional;

namespace Macaron.Optics;

public static class SetterExtensions
{
    public static Setter<T, TValue2> Compose<T, TValue1, TValue2>(
        this Setter<T, TValue1> setter,
        Constructor<TValue1, TValue2> constructor
    )
    {
        return Setter<T, TValue2>.Of(setter: (source, value) =>
        {
            var newValue1 = constructor.Construct(value);
            var newValue0 = setter.Set(source, newValue1);

            return newValue0;
        });
    }

    public static Setter<T, TValue2> Compose<T, TValue1, TValue2>(
        this Setter<T, TValue1> setter,
        Prism<TValue1, TValue2> prism
    )
    {
        return Setter<T, TValue2>.Of(setter: (source, value) =>
        {
            var newValue1 = prism.Construct(value);
            var newValue0 = setter.Set(source, newValue1);

            return newValue0;
        });
    }

    public static Setter<T, TValue2> Compose<T, TValue1, TValue2>(
        this Setter<T, TValue1> setter,
        Iso<TValue1, TValue2> iso
    )
    {
        return Setter<T, TValue2>.Of(setter: (source, value) =>
        {
            var newValue1 = iso.Construct(value);
            var newValue0 = setter.Set(source, newValue1);

            return newValue0;
        });
    }

    public static Setter<T, TValue> Transform<T, TValue>(
        this Setter<T, TValue> setter,
        Func<T, TValue, TValue> mapSet
    )
    {
        return Setter<T, TValue>.Of(setter: (source, value) =>
        {
            var newValue1 = mapSet(source, value);
            var newValue0 = setter.Set(source, newValue1);

            return newValue0;
        });
    }

    public static Setter<T, TValue> Transform<T, TValue>(
        this Setter<T, TValue> setter,
        Func<TValue, TValue> mapSet
    )
    {
        return Setter<T, TValue>.Of(setter: (source, value) =>
        {
            var newValue1 = mapSet(value);
            var newValue0 = setter.Set(source, newValue1);

            return newValue0;
        });
    }

    public static Optional<T, TValue> ToOptional<T, TValue>(
        this Setter<T, TValue> setter,
        Func<T, Maybe<TValue>> optionalGetter
    )
    {
        return Optional<T, TValue>.Of(
            optionalGetter: optionalGetter,
            setter: setter.Set
        );
    }

    public static Optional<T, TValue> ToOptional<T, TValue>(
        this Setter<T, TValue> setter,
        OptionalGetter<T, TValue> optionalGetter
    )
    {
        return Optional<T, TValue>.Of(
            optionalGetter: optionalGetter,
            setter: setter
        );
    }

    public static Optional<T, TValue> ToOptional<T, TValue>(
        this Setter<T, TValue> setter,
        Func<T, TValue> getter
    )
    {
        return Optional<T, TValue>.Of(
            getter: getter,
            setter: setter.Set
        );
    }

    public static Optional<T, TValue> ToOptional<T, TValue>(
        this Setter<T, TValue> setter,
        Getter<T, TValue> getter
    )
    {
        return Optional<T, TValue>.Of(
            getter: getter,
            setter: setter
        );
    }

    public static Lens<T, TValue> ToLens<T, TValue>(
        this Setter<T, TValue> setter,
        Func<T, TValue> getter
    )
    {
        return Lens<T, TValue>.Of(
            getter: getter,
            setter: setter.Set
        );
    }

    public static Lens<T, TValue> ToLens<T, TValue>(
        this Setter<T, TValue> setter,
        Getter<T, TValue> getter
    )
    {
        return Lens<T, TValue>.Of(
            getter: getter,
            setter: setter
        );
    }

    public static Lens<T, TValue> ToLens<T, TValue>(
        this Setter<T, TValue> setter,
        Func<T, Maybe<TValue>> optionalGetter,
        Func<T, TValue> getDefaultValue
    )
    {
        return OptionalGetter<T, TValue>.Of(optionalGetter: optionalGetter)
            .ToLens(setter, getDefaultValue);
    }

    public static Lens<T, TValue> ToLens<T, TValue>(
        this Setter<T, TValue> setter,
        Func<T, Maybe<TValue>> optionalGetter,
        Func<TValue> getDefaultValue
    )
    {
        return OptionalGetter<T, TValue>.Of(optionalGetter: optionalGetter)
            .ToLens(setter, getDefaultValue);
    }

    public static Lens<T, TValue> ToLens<T, TValue>(
        this Setter<T, TValue> setter,
        Func<T, Maybe<TValue>> optionalGetter,
        TValue defaultValue
    )
    {
        return OptionalGetter<T, TValue>.Of(optionalGetter: optionalGetter)
            .ToLens(setter, defaultValue);
    }

    public static Lens<T, TValue> ToLens<T, TValue>(
        this Setter<T, TValue> setter,
        OptionalGetter<T, TValue> optionalGetter,
        Func<T, TValue> getDefaultValue
    )
    {
        return optionalGetter.ToLens(setter, getDefaultValue);
    }

    public static Lens<T, TValue> ToLens<T, TValue>(
        this Setter<T, TValue> setter,
        OptionalGetter<T, TValue> optionalGetter,
        Func<TValue> getDefaultValue
    )
    {
        return optionalGetter.ToLens(setter, getDefaultValue);
    }

    public static Lens<T, TValue> ToLens<T, TValue>(
        this Setter<T, TValue> setter,
        OptionalGetter<T, TValue> optionalGetter,
        TValue defaultValue
    )
    {
        return optionalGetter.ToLens(setter, defaultValue);
    }
}
