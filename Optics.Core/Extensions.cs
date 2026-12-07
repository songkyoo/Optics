using System.Collections.Immutable;
using Macaron.Functional;

using static Macaron.Functional.Maybe;

namespace Macaron.Optics;

public static class Extensions
{
    public static Optional<T, TValue> Key<T, TKey, TValue>(
        this Lens<T, ImmutableDictionary<TKey, TValue>> lens,
        TKey key
    ) where TKey : notnull
    {
        return lens.At(
            getter: static (dict, key) => dict.GetItem(key),
            setter: static (dict, key, value) => dict.SetItem(key, value),
            index: key
        );
    }

    public static Optional<T, TValue> Key<T, TKey, TValue>(
        this Lens<T, ImmutableSortedDictionary<TKey, TValue>> lens,
        TKey key
    ) where TKey : notnull
    {
        return lens.At(
            getter: static (dict, key) => dict.GetItem(key),
            setter: static (dict, key, value) => dict.SetItem(key, value),
            index: key
        );
    }

    public static Optional<T, TValue> Index<T, TValue>(
        this Lens<T, ImmutableList<TValue>> lens,
        int index
    )
    {
        return Optional<T, TValue>.Of(
            optionalGetter: source => lens.Get(source).GetItem(index),
            setter: (source, value) =>
            {
                var list = lens.Get(source);

                if (!index.IsWithinBoundsOf(list))
                {
                    return source;
                }

                return lens.Set(source, list.SetItem(index, value));
            }
        );
    }

    public static Optional<T, TValue> Index<T, TValue>(
        this Lens<T, ImmutableArray<TValue>> lens,
        int index
    )
    {
        return Optional<T, TValue>.Of(
            optionalGetter: source => lens.Get(source).GetItem(index),
            setter: (source, value) =>
            {
                var array = lens.Get(source);

                if (!index.IsWithinBoundsOf(array))
                {
                    return source;
                }

                return lens.Set(source, array.SetItem(index, value));
            }
        );
    }

    public static Lens<T, TValue> IndexOrThrow<T, TValue>(
        this Lens<T, ImmutableList<TValue>> lens,
        int index
    )
    {
        var item = Lens<ImmutableList<TValue>, TValue>.Of(
            getter: list => list[index],
            setter: (list, value) => list.SetItem(index, value)
        );

        return lens.Compose(item);
    }

    public static Lens<T, TValue> IndexOrThrow<T, TValue>(
        this Lens<T, ImmutableArray<TValue>> lens,
        int index
    )
    {
        var item = Lens<ImmutableArray<TValue>, TValue>.Of(
            getter: array => array[index],
            setter: (array, value) => array.SetItem(index, value)
        );

        return lens.Compose(item);
    }

    public static Optional<T, TIndexedValue> At<T, TValue, TIndex, TIndexedValue>(
        this Lens<T, TValue> lens,
        Func<TValue, TIndex, Maybe<TIndexedValue>> getter,
        Func<TValue, TIndex, TIndexedValue, TValue> setter,
        TIndex index
    ) where TIndex : notnull
    {
        return Optional<T, TIndexedValue>.Of(
            optionalGetter: source => getter(lens.Get(source), index),
            setter: (source, value) => lens.Set(source, setter(lens.Get(source), index, value))
        );
    }

    public static Lens<T, TValue> OrElse<T, TValue>(
        this Optional<T, TValue> optional,
        Func<T, TValue> getDefaultValue
    )
    {
        return optional.ToLens(getDefaultValue);
    }

    public static Lens<T, TValue> OrElse<T, TValue>(
        this Optional<T, TValue> optional,
        Func<TValue> getDefaultValue
    )
    {
        return optional.ToLens(getDefaultValue);
    }

    public static Lens<T, TValue> OrElse<T, TValue>(
        this Optional<T, TValue> optional,
        TValue defaultValue
    )
    {
        return optional.ToLens(defaultValue);
    }
}

file static class FileScopeExtensions
{
    public static Maybe<TValue> GetItem<TKey, TValue>(this ImmutableDictionary<TKey, TValue> dict, TKey key)
        where TKey : notnull
    {
        return dict.TryGetValue(key, out var value) ? Just(value) : Nothing<TValue>();
    }

    public static Maybe<TValue> GetItem<TKey, TValue>(this ImmutableSortedDictionary<TKey, TValue> dict, TKey key)
        where TKey : notnull
    {
        return dict.TryGetValue(key, out var value) ? Just(value) : Nothing<TValue>();
    }

    public static Maybe<T> GetItem<T>(this ImmutableList<T> list, int index)
    {
        return index.IsWithinBoundsOf(list) ? Just(list[index]) : Nothing<T>();
    }

    public static Maybe<T> GetItem<T>(this ImmutableArray<T> array, int index)
    {
        return index.IsWithinBoundsOf(array) ? Just(array[index]) : Nothing<T>();
    }

    public static bool IsWithinBoundsOf<T>(this int value, IReadOnlyList<T> list)
    {
        return value >= 0 && value < list.Count;
    }
}
