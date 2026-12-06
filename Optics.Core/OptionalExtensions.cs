using Macaron.Functional;

using static Macaron.Functional.Maybe;

namespace Macaron.Optics;

public static class OptionalExtensions
{
    public static OptionalGetter<T, TValue2> Compose<T, TValue1, TValue2>(
        this Optional<T, TValue1> optional,
        Func<Maybe<TValue1>, Maybe<TValue2>> optionalGetter
    )
    {
        return OptionalGetter<T, TValue2>.Of(optionalGetter: source =>
        {
            var value0 = source;
            var value1 = optional.Get(value0);
            var value2 = optionalGetter(value1);

            return value2;
        });
    }

    public static OptionalGetter<T, TValue2> Compose<T, TValue1, TValue2>(
        this Optional<T, TValue1> optional,
        OptionalGetter<TValue1, TValue2> optionalGetter
    )
    {
        return optional.ToOptionalGetter().Compose(optionalGetter);
    }

    public static Getter<T, TValue2> Compose<T, TValue1, TValue2>(
        this Optional<T, TValue1> optional,
        OptionalGetter<TValue1, TValue2> optionalGetter,
        Func<T, TValue2> getDefaultValue
    )
    {
        return optional.Compose(optionalGetter).ToGetter(getDefaultValue);
    }

    public static Getter<T, TValue2> Compose<T, TValue1, TValue2>(
        this Optional<T, TValue1> optional,
        OptionalGetter<TValue1, TValue2> optionalGetter,
        Func<TValue2> getDefaultValue
    )
    {
        return optional.Compose(optionalGetter).ToGetter(getDefaultValue);
    }

    public static Getter<T, TValue2> Compose<T, TValue1, TValue2>(
        this Optional<T, TValue1> optional,
        OptionalGetter<TValue1, TValue2> optionalGetter,
        TValue2 defaultValue
    )
    {
        return optional.Compose(optionalGetter).ToGetter(defaultValue);
    }

    public static OptionalGetter<T, TValue2> Compose<T, TValue1, TValue2>(
        this Optional<T, TValue1> optional,
        OptionalGetter<Maybe<TValue1>, TValue2> optionalGetter
    )
    {
        return OptionalGetter<T, TValue2>.Of(optionalGetter: source =>
        {
            var value0 = source;
            var value1 = optional.Get(value0);
            var value2 = optionalGetter.Get(value1);

            return value2;
        });
    }

    public static Getter<T, TValue2> Compose<T, TValue1, TValue2>(
        this Optional<T, TValue1> optional,
        Func<Maybe<TValue1>, TValue2> getter
    )
    {
        return Getter<T, TValue2>.Of(getter: source =>
        {
            var value0 = source;
            var value1 = optional.Get(value0);
            var value2 = getter(value1);

            return value2;
        });
    }

    public static OptionalGetter<T, TValue2> Compose<T, TValue1, TValue2>(
        this Optional<T, TValue1> optional,
        Getter<TValue1, TValue2> getter
    )
    {
        return optional.ToOptionalGetter().Compose(getter);
    }

    public static Getter<T, TValue2> Compose<T, TValue1, TValue2>(
        this Optional<T, TValue1> optional,
        Getter<TValue1, TValue2> getter,
        Func<T, TValue2> getDefaultValue
    )
    {
        return optional.Compose(getter).ToGetter(getDefaultValue);
    }

    public static Getter<T, TValue2> Compose<T, TValue1, TValue2>(
        this Optional<T, TValue1> optional,
        Getter<TValue1, TValue2> getter,
        Func<TValue2> getDefaultValue
    )
    {
        return optional.Compose(getter).ToGetter(getDefaultValue);
    }

    public static Getter<T, TValue2> Compose<T, TValue1, TValue2>(
        this Optional<T, TValue1> optional,
        Getter<TValue1, TValue2> getter,
        TValue2 defaultValue
    )
    {
        return optional.Compose(getter).ToGetter(defaultValue);
    }

    public static Getter<T, TValue2> Compose<T, TValue1, TValue2>(
        this Optional<T, TValue1> optional,
        Getter<Maybe<TValue1>, TValue2> getter
    )
    {
        return Getter<T, TValue2>.Of(getter: source =>
        {
            var value0 = source;
            var value1 = optional.Get(value0);
            var value2 = getter.Get(value1);

            return value2;
        });
    }

    public static Optional<T, TValue2> Compose<T, TValue1, TValue2>(
        this Optional<T, TValue1> optional1,
        Optional<TValue1, TValue2> optional2
    )
    {
        return Optional<T, TValue2>.Of(
            optionalGetter: source =>
            {
                var value0 = source;
                var value1 = optional1.Get(value0);
                var value2 = value1.IsJust ? optional2.Get(value1.Value) : Nothing<TValue2>();

                return value2;
            },
            setter: (source, value) =>
            {
                var value0 = source;
                var value1 = optional1.Get(value0);

                var newValue1 = value1.IsJust ? Just(optional2.Set(value1.Value, value)) : Nothing<TValue1>();
                var newValue0 = newValue1.IsJust ? optional1.Set(source, newValue1.Value) : source;

                return newValue0;
            }
        );
    }

    public static Optional<T, TValue2> Compose<T, TValue1, TValue2>(
        this Optional<T, TValue1> optional1,
        Optional<Maybe<TValue1>, TValue2> optional2
    )
    {
        return Optional<T, TValue2>.Of(
            optionalGetter: source =>
            {
                var value0 = source;
                var value1 = optional1.Get(value0);
                var value2 = optional2.Get(value1);

                return value2;
            },
            setter: (source, value) =>
            {
                var value0 = source;
                var value1 = optional1.Get(value0);

                var newValue1 = optional2.Set(value1, value);
                var newValue0 = newValue1.IsJust ? optional1.Set(source, newValue1.Value): source;

                return newValue0;
            }
        );
    }

    public static Lens<T, TValue2> Compose<T, TValue1, TValue2>(
        this Optional<T, TValue1> optional1,
        Optional<Maybe<TValue1>, TValue2> optional2,
        Func<T, TValue2> getDefaultValue
    )
    {
        return Lens<T, TValue2>.Of(
            getter: source =>
            {
                var value1 = optional1.Get(source);
                var value2 = optional2.Get(value1) is { IsJust: true } just ? just.Value : getDefaultValue(source);

                return value2;
            },
            setter: (source, value) =>
            {
                var value1 = optional1.Get(source);
                var newValue1 = optional2.Set(value1, value);
                var newValue0 = newValue1.IsJust ? optional1.Set(source, newValue1.Value) : source;

                return newValue0;
            }
        );
    }

    public static Lens<T, TValue2> Compose<T, TValue1, TValue2>(
        this Optional<T, TValue1> optional1,
        Optional<Maybe<TValue1>, TValue2> optional2,
        Func<TValue2> getDefaultValue
    )
    {
        return Lens<T, TValue2>.Of(
            getter: source =>
            {
                var value1 = optional1.Get(source);
                var value2 = optional2.Get(value1) is { IsJust: true } just ? just.Value : getDefaultValue();

                return value2;
            },
            setter: (source, value) =>
            {
                var value1 = optional1.Get(source);
                var newValue1 = optional2.Set(value1, value);
                var newValue0 = newValue1.IsJust ? optional1.Set(source, newValue1.Value) : source;

                return newValue0;
            }
        );
    }

    public static Lens<T, TValue2> Compose<T, TValue1, TValue2>(
        this Optional<T, TValue1> optional1,
        Optional<Maybe<TValue1>, TValue2> optional2,
        TValue2 defaultValue
    )
    {
        return Lens<T, TValue2>.Of(
            getter: source =>
            {
                var value1 = optional1.Get(source);
                var value2 = optional2.Get(value1).GetOrElse(defaultValue);

                return value2;
            },
            setter: (source, value) =>
            {
                var value1 = optional1.Get(source);
                var newValue1 = optional2.Set(value1, value);
                var newValue0 = newValue1.IsJust ? optional1.Set(source, newValue1.Value) : source;

                return newValue0;
            }
        );
    }

    public static Optional<T, TValue2> Compose<T, TValue1, TValue2>(
        this Optional<T, TValue1> optional,
        Lens<TValue1, TValue2> lens
    )
    {
        return Optional<T, TValue2>.Of(
            optionalGetter: source =>
            {
                var value1 = optional.Get(source);
                var value2 = value1.IsJust ? Just(lens.Get(value1.Value)) : Nothing<TValue2>();

                return value2;
            },
            setter: (source, value) =>
            {
                var value1 = optional.Get(source);
                if (value1.IsNothing)
                {
                    return source;
                }

                var newValue1 = lens.Set(value1.Value, value);
                var newValue0 = optional.Set(source, newValue1);

                return newValue0;
            }
        );
    }

    public static Lens<T, TValue2> Compose<T, TValue1, TValue2>(
        this Optional<T, TValue1> optional,
        Lens<TValue1, TValue2> lens,
        Func<T, TValue1> getDefaultValue
    )
    {
        return Lens<T, TValue2>.Of(
            getter: source =>
            {
                var value0 = source;
                var value1 = optional.Get(value0);
                var value2 = lens.Get(value1 is { IsJust: true } just ? just.Value : getDefaultValue(source));

                return value2;
            },
            setter: (source, value) =>
            {
                var value0 = source;
                var value1 = optional.Get(value0);

                if (value1.IsNothing)
                {
                    return value0;
                }

                var newValue1 = lens.Set(value1.Value, value);
                var newValue0 = optional.Set(source, newValue1);

                return newValue0;
            }
        );
    }

    public static Lens<T, TValue2> Compose<T, TValue1, TValue2>(
        this Optional<T, TValue1> optional,
        Lens<TValue1, TValue2> lens,
        Func<TValue1> getDefaultValue
    )
    {
        return Lens<T, TValue2>.Of(
            getter: source =>
            {
                var value0 = source;
                var value1 = optional.Get(value0);
                var value2 = lens.Get(value1 is { IsJust: true } just ? just.Value : getDefaultValue());

                return value2;
            },
            setter: (source, value) =>
            {
                var value0 = source;
                var value1 = optional.Get(value0);

                if (value1.IsNothing)
                {
                    return value0;
                }

                var newValue1 = lens.Set(value1.Value, value);
                var newValue0 = optional.Set(source, newValue1);

                return newValue0;
            }
        );
    }

    public static Lens<T, TValue2> Compose<T, TValue1, TValue2>(
        this Optional<T, TValue1> optional,
        Lens<TValue1, TValue2> lens,
        TValue1 defaultValue
    )
    {
        return Lens<T, TValue2>.Of(
            getter: source =>
            {
                var value0 = source;
                var value1 = optional.Get(value0);
                var value2 = lens.Get(value1.GetOrElse(defaultValue));

                return value2;
            },
            setter: (source, value) =>
            {
                var value0 = source;
                var value1 = optional.Get(value0);

                if (value1.IsNothing)
                {
                    return value0;
                }

                var newValue1 = lens.Set(value1.Value, value);
                var newValue0 = optional.Set(source, newValue1);

                return newValue0;
            }
        );
    }

    public static Optional<T, TValue2> Compose<T, TValue1, TValue2>(
        this Optional<T, TValue1> optional,
        Prism<TValue1, TValue2> prism
    )
    {
        return Optional<T, TValue2>.Of(
            optionalGetter: source =>
            {
                var value1 = optional.Get(source);
                var value2 = value1.IsJust ? prism.Get(value1.Value) : Nothing<TValue2>();

                return value2;
            },
            setter: (source, value) =>
            {
                var value1 = optional.Get(source);
                if (value1.IsNothing)
                {
                    return source;
                }

                var newValue1 = prism.Construct(value);
                var newValue0 = optional.Set(source, newValue1);

                return newValue0;
            }
        );
    }

    public static Lens<T, TValue2> Compose<T, TValue1, TValue2>(
        this Optional<T, TValue1> optional,
        Prism<TValue1, TValue2> prism,
        Func<T, TValue2> getDefaultValue
    )
    {
        return Lens<T, TValue2>.Of(
            getter: source =>
            {
                var value1 = optional.Get(source);
                var value2 = value1 is { IsJust: true } just && prism.Get(just.Value) is { IsJust: true } just2
                    ? just2.Value
                    : getDefaultValue(source);

                return value2;
            },
            setter: (source, value) =>
            {
                var value1 = optional.Get(source);
                if (value1.IsNothing)
                {
                    return source;
                }

                var newValue1 = prism.Construct(value);
                var newValue0 = optional.Set(source, newValue1);

                return newValue0;
            }
        );
    }

    public static Lens<T, TValue2> Compose<T, TValue1, TValue2>(
        this Optional<T, TValue1> optional,
        Prism<TValue1, TValue2> prism,
        Func<TValue2> getDefaultValue
    )
    {
        return Lens<T, TValue2>.Of(
            getter: source =>
            {
                var value1 = optional.Get(source);
                var value2 = value1 is { IsJust: true } just && prism.Get(just.Value) is { IsJust: true } just2
                    ? just2.Value
                    : getDefaultValue();

                return value2;
            },
            setter: (source, value) =>
            {
                var value1 = optional.Get(source);
                if (value1.IsNothing)
                {
                    return source;
                }

                var newValue1 = prism.Construct(value);
                var newValue0 = optional.Set(source, newValue1);

                return newValue0;
            }
        );
    }

    public static Lens<T, TValue2> Compose<T, TValue1, TValue2>(
        this Optional<T, TValue1> optional,
        Prism<TValue1, TValue2> prism,
        TValue2 defaultValue
    )
    {
        return Lens<T, TValue2>.Of(
            getter: source =>
            {
                var value1 = optional.Get(source);
                var value2 = value1 is { IsJust: true } just
                    ? prism.Get(just.Value).GetOrElse(defaultValue)
                    : defaultValue;

                return value2;
            },
            setter: (source, value) =>
            {
                var value1 = optional.Get(source);
                if (value1.IsNothing)
                {
                    return source;
                }

                var newValue1 = prism.Construct(value);
                var newValue0 = optional.Set(source, newValue1);

                return newValue0;
            }
        );
    }

    public static Optional<T, TValue2> Compose<T, TValue1, TValue2>(
        this Optional<T, TValue1> optional,
        Iso<TValue1, TValue2> iso
    )
    {
        return Optional<T, TValue2>.Of(
            optionalGetter: source =>
            {
                var value1 = optional.Get(source);
                var value2 = value1.IsJust ? Just(iso.Get(value1.Value)) : Nothing<TValue2>();

                return value2;
            },
            setter: (source, value) =>
            {
                var value1 = optional.Get(source);
                if (value1.IsNothing)
                {
                    return source;
                }

                var newValue1 = iso.Construct(value);
                var newValue0 = optional.Set(source, newValue1);

                return newValue0;
            }
        );
    }

    public static Lens<T, TValue2> Compose<T, TValue1, TValue2>(
        this Optional<T, TValue1> optional,
        Iso<TValue1, TValue2> iso,
        Func<T, TValue1> getDefaultValue
    )
    {
        return Lens<T, TValue2>.Of(
            getter: source =>
            {
                var value1 = optional.Get(source);
                var value2 = iso.Get(value1 is { IsJust: true } just ? just.Value : getDefaultValue(source));

                return value2;
            },
            setter: (source, value) =>
            {
                var value1 = optional.Get(source);
                if (value1.IsNothing)
                {
                    return source;
                }

                var newValue1 = iso.Construct(value);
                var newValue0 = optional.Set(source, newValue1);

                return newValue0;
            }
        );
    }

    public static Lens<T, TValue2> Compose<T, TValue1, TValue2>(
        this Optional<T, TValue1> optional,
        Iso<TValue1, TValue2> iso,
        Func<TValue1> getDefaultValue
    )
    {
        return Lens<T, TValue2>.Of(
            getter: source =>
            {
                var value1 = optional.Get(source);
                var value2 = iso.Get(value1 is { IsJust: true } just ? just.Value : getDefaultValue());

                return value2;
            },
            setter: (source, value) =>
            {
                var value1 = optional.Get(source);
                if (value1.IsNothing)
                {
                    return source;
                }

                var newValue1 = iso.Construct(value);
                var newValue0 = optional.Set(source, newValue1);

                return newValue0;
            }
        );
    }

    public static Lens<T, TValue2> Compose<T, TValue1, TValue2>(
        this Optional<T, TValue1> optional,
        Iso<TValue1, TValue2> iso,
        TValue1 defaultValue
    )
    {
        return Lens<T, TValue2>.Of(
            getter: source =>
            {
                var value1 = optional.Get(source);
                var value2 = iso.Get(value1.GetOrElse(defaultValue));

                return value2;
            },
            setter: (source, value) =>
            {
                var value1 = optional.Get(source);
                if (value1.IsNothing)
                {
                    return source;
                }

                var newValue1 = iso.Construct(value);
                var newValue0 = optional.Set(source, newValue1);

                return newValue0;
            }
        );
    }

    public static Setter<T, TValue2> Compose<T, TValue1, TValue2>(
        this Optional<T, TValue1> optional,
        Constructor<TValue1, TValue2> constructor
    )
    {
        return Setter<T, TValue2>.Of(setter: (source, value) =>
        {
            var newValue1 = constructor.Construct(value);
            var newValue0 = optional.Set(source, newValue1);

            return newValue0;
        });
    }

    public static Setter<T, TValue2> Compose<T, TValue1, TValue2>(
        this Optional<T, TValue1> optional,
        Setter<TValue1, TValue2> setter
    )
    {
        return Setter<T, TValue2>.Of(setter: (source, value) =>
        {
            var value1 = optional.Get(source);
            if (value1.IsNothing)
            {
                return source;
            }

            var newValue1 = setter.Set(value1.Value, value);
            var newValue0 = optional.Set(source, newValue1);

            return newValue0;
        });
    }

    public static Optional<Maybe<T>, TValue2> Compose<T, TValue1, TValue2>(
        this Optional<Maybe<T>, TValue1> optional1,
        Optional<Maybe<TValue1>, TValue2> optional2
    )
    {
        return Optional<Maybe<T>, TValue2>.Of(
            optionalGetter: source =>
            {
                var value0 = source;
                var value1 = optional1.Get(value0);
                var value2 = optional2.Get(value1);

                return value2;
            },
            setter: (source, value) =>
            {
                var value0 = source;
                var value1 = optional1.Get(value0);

                var newValue1 = optional2.Set(value1, value);
                var newValue0 = newValue1.IsJust ? optional1.Set(source, newValue1.Value): source;

                return newValue0;
            }
        );
    }

    public static Lens<T, TValue2> Compose<T, TValue1, TValue2>(
        this Optional<Maybe<T>, TValue1> optional,
        Lens<TValue1, TValue2> lens,
        Func<T, TValue1> getDefaultValue
    )
    {
        return Lens<T, TValue2>.Of(
            getter: source =>
            {
                var value0 = source;
                var value1 = optional.Get(Just(value0));
                var value2 = lens.Get(value1 is { IsJust: true } ? value1.Value : getDefaultValue(source));

                return value2;
            },
            setter: (source, value) =>
            {
                var value0 = source;
                var value1 = optional.Get(Just(value0));

                if (value1.IsNothing)
                {
                    return value0;
                }

                var newValue1 = lens.Set(value1.Value, value);
                var newValue0 = optional.Set(Just(source), newValue1);

                return newValue0.IsJust ? newValue0.Value : source;
            }
        );
    }

    public static Lens<T, TValue2> Compose<T, TValue1, TValue2>(
        this Optional<Maybe<T>, TValue1> optional,
        Lens<TValue1, TValue2> lens,
        Func<TValue1> getDefaultValue
    )
    {
        return Lens<T, TValue2>.Of(
            getter: source =>
            {
                var value0 = source;
                var value1 = optional.Get(Just(value0));
                var value2 = lens.Get(value1 is { IsJust: true } ? value1.Value : getDefaultValue());

                return value2;
            },
            setter: (source, value) =>
            {
                var value0 = source;
                var value1 = optional.Get(Just(value0));

                if (value1.IsNothing)
                {
                    return value0;
                }

                var newValue1 = lens.Set(value1.Value, value);
                var newValue0 = optional.Set(Just(source), newValue1);

                return newValue0.IsJust ? newValue0.Value : source;
            }
        );
    }

    public static Lens<T, TValue2> Compose<T, TValue1, TValue2>(
        this Optional<Maybe<T>, TValue1> optional,
        Lens<TValue1, TValue2> lens,
        TValue1 defaultValue
    )
    {
        return Lens<T, TValue2>.Of(
            getter: source =>
            {
                var value0 = source;
                var value1 = optional.Get(Just(value0));
                var value2 = lens.Get(value1 is { IsJust: true } ? value1.Value : defaultValue);

                return value2;
            },
            setter: (source, value) =>
            {
                var value0 = source;
                var value1 = optional.Get(Just(value0));

                if (value1.IsNothing)
                {
                    return value0;
                }

                var newValue1 = lens.Set(value1.Value, value);
                var newValue0 = optional.Set(Just(source), newValue1);

                return newValue0.IsJust ? newValue0.Value : source;
            }
        );
    }

    public static Lens<T, TValue2> Compose<T, TValue1, TValue2>(
        this Optional<Maybe<T>, TValue1> optional,
        Iso<TValue1, TValue2> iso,
        Func<T, TValue1> getDefaultValue
    )
    {
        return Lens<T, TValue2>.Of(
            getter: source =>
            {
                var value0 = source;
                var value1 = optional.Get(Just(value0));
                var value2 = iso.Get(value1 is { IsJust: true } ? value1.Value : getDefaultValue(source));

                return value2;
            },
            setter: (source, value) =>
            {
                var value0 = source;
                var value1 = optional.Get(Just(value0));

                if (value1.IsNothing)
                {
                    return value0;
                }

                var newValue1 = iso.Construct(value);
                var newValue0 = optional.Set(Just(source), newValue1);

                return newValue0.IsJust ? newValue0.Value : source;
            }
        );
    }

    public static Lens<T, TValue2> Compose<T, TValue1, TValue2>(
        this Optional<Maybe<T>, TValue1> optional,
        Iso<TValue1, TValue2> iso,
        Func<TValue1> getDefaultValue
    )
    {
        return Lens<T, TValue2>.Of(
            getter: source =>
            {
                var value0 = source;
                var value1 = optional.Get(Just(value0));
                var value2 = iso.Get(value1 is { IsJust: true } ? value1.Value : getDefaultValue());

                return value2;
            },
            setter: (source, value) =>
            {
                var value0 = source;
                var value1 = optional.Get(Just(value0));

                if (value1.IsNothing)
                {
                    return value0;
                }

                var newValue1 = iso.Construct(value);
                var newValue0 = optional.Set(Just(source), newValue1);

                return newValue0.IsJust ? newValue0.Value : source;
            }
        );
    }

    public static Lens<T, TValue2> Compose<T, TValue1, TValue2>(
        this Optional<Maybe<T>, TValue1> optional,
        Iso<TValue1, TValue2> iso,
        TValue1 defaultValue
    )
    {
        return Lens<T, TValue2>.Of(
            getter: source =>
            {
                var value0 = source;
                var value1 = optional.Get(Just(value0));
                var value2 = iso.Get(value1 is { IsJust: true } ? value1.Value : defaultValue);

                return value2;
            },
            setter: (source, value) =>
            {
                var value0 = source;
                var value1 = optional.Get(Just(value0));

                if (value1.IsNothing)
                {
                    return value0;
                }

                var newValue1 = iso.Construct(value);
                var newValue0 = optional.Set(Just(source), newValue1);

                return newValue0.IsJust ? newValue0.Value : source;
            }
        );
    }

    public static Optional<T, TValue> Transform<T, TValue>(
        this Optional<T, TValue> optional,
        Func<T, TValue, Maybe<TValue>>? mapGet = null,
        Func<T, TValue, TValue>? mapSet = null
    )
    {
        return Optional<T, TValue>.Of(
            optionalGetter: source =>
            {
                var value = optional.Get(source);
                if (value.IsNothing)
                {
                    return value;
                }

                return mapGet?.Invoke(source, value.Value) ?? value;
            },
            setter: (source, value) =>
            {
                return optional.Set(source, mapSet != null ? mapSet(source, value) : value);
            }
        );
    }

    public static Optional<T, TValue> Transform<T, TValue>(
        this Optional<T, TValue> optional,
        Func<TValue, Maybe<TValue>>? mapGet = null,
        Func<TValue, TValue>? mapSet = null
    )
    {
        return Optional<T, TValue>.Of(
            optionalGetter: source =>
            {
                var value = optional.Get(source);
                if (value.IsNothing)
                {
                    return value;
                }

                return mapGet?.Invoke(value.Value) ?? value;
            },
            setter: (source, value) =>
            {
                return optional.Set(source, mapSet != null ? mapSet(value) : value);
            }
        );
    }

    public static T Modify<T, TValue>(
        this Optional<T, TValue> optional,
        T source,
        Func<T, TValue, Maybe<TValue>> modifier
    )
    {
        var value = optional.Get(source);
        if (value.IsNothing)
        {
            return source;
        }

        var newValue = modifier(source, value.Value);
        if (newValue.IsNothing)
        {
            return source;
        }

        var newSource = optional.Set(source, newValue.Value);
        return newSource;
    }

    public static T Modify<T, TValue>(
        this Optional<T, TValue> optional,
        T source,
        Func<TValue, Maybe<TValue>> modifier
    )
    {
        var value = optional.Get(source);
        if (value.IsNothing)
        {
            return source;
        }

        var newValue = modifier(value.Value);
        if (newValue.IsNothing)
        {
            return source;
        }

        var newSource = optional.Set(source, newValue.Value);
        return newSource;
    }

    public static OptionalGetter<T, TValue> ToOptionalGetter<T, TValue>(
        this Optional<T, TValue> optional
    )
    {
        return OptionalGetter<T, TValue>.Of(
            optionalGetter: optional.Get
        );
    }

    public static Getter<T, TValue> ToGetter<T, TValue>(
        this Optional<T, TValue> optional,
        Func<T, TValue> getDefaultValue
    )
    {
        return Getter<T, TValue>.Of(
            getter: source => optional.Get(source) is { IsJust: true } just ? just.Value : getDefaultValue(source)
        );
    }

    public static Getter<T, TValue> ToGetter<T, TValue>(
        this Optional<T, TValue> optional,
        Func<TValue> getDefaultValue
    )
    {
        return Getter<T, TValue>.Of(
            getter: source => optional.Get(source) is { IsJust: true } just ? just.Value : getDefaultValue()
        );
    }

    public static Getter<T, TValue> ToGetter<T, TValue>(
        this Optional<T, TValue> optional,
        TValue defaultValue
    )
    {
        return Getter<T, TValue>.Of(
            getter: source => optional.Get(source) is { IsJust: true } just ? just.Value : defaultValue
        );
    }

    public static Setter<T, TValue> ToSetter<T, TValue>(
        this Optional<T, TValue> optional
    )
    {
        return Setter<T, TValue>.Of(
            setter: optional.Set
        );
    }

    public static Lens<T, TValue> ToLens<T, TValue>(
        this Optional<T, TValue> optional,
        Func<T, TValue> getDefaultValue
    )
    {
        return Lens<T, TValue>.Of(
            getter: source => optional.Get(source) is { IsJust: true } just ? just.Value : getDefaultValue(source),
            setter: optional.Set
        );
    }

    public static Lens<T, TValue> ToLens<T, TValue>(
        this Optional<T, TValue> optional,
        Func<TValue> getDefaultValue
    )
    {
        return Lens<T, TValue>.Of(
            getter: source => optional.Get(source) is { IsJust: true } just ? just.Value : getDefaultValue(),
            setter: optional.Set
        );
    }

    public static Lens<T, TValue> ToLens<T, TValue>(
        this Optional<T, TValue> optional,
        TValue defaultValue
    )
    {
        return Lens<T, TValue>.Of(
            getter: source => optional.Get(source) is { IsJust: true } just ? just.Value : defaultValue,
            setter: optional.Set
        );
    }

    public static Prism<T, TValue> ToPrism<T, TValue>(
        this Optional<T, TValue> optional,
        Func<TValue, T> constructor
    )
    {
        return Prism<T, TValue>.Of(
            optionalGetter: optional.Get,
            constructor: constructor
        );
    }

    public static Prism<T, TValue> ToPrism<T, TValue>(
        this Optional<T, TValue> optional,
        Constructor<T, TValue> constructor
    )
    {
        return Prism<T, TValue>.Of(
            optionalGetter: optional.Get,
            constructor: constructor.Construct
        );
    }

    public static Iso<T, TValue> ToIso<T, TValue>(
        this Optional<T, TValue> optional,
        Func<TValue, T> constructor,
        Func<T, TValue> getDefaultValue
    )
    {
        return Iso<T, TValue>.Of(
            getter: source => optional.Get(source) is { IsJust: true } just ? just.Value : getDefaultValue(source),
            constructor: constructor
        );
    }

    public static Iso<T, TValue> ToIso<T, TValue>(
        this Optional<T, TValue> optional,
        Func<TValue, T> constructor,
        Func<TValue> getDefaultValue
    )
    {
        return Iso<T, TValue>.Of(
            getter: source => optional.Get(source) is { IsJust: true } just ? just.Value : getDefaultValue(),
            constructor: constructor
        );
    }

    public static Iso<T, TValue> ToIso<T, TValue>(
        this Optional<T, TValue> optional,
        Func<TValue, T> constructor,
        TValue defaultValue
    )
    {
        return Iso<T, TValue>.Of(
            getter: source => optional.Get(source) is { IsJust: true } just ? just.Value : defaultValue,
            constructor: constructor
        );
    }

    public static Iso<T, TValue> ToIso<T, TValue>(
        this Optional<T, TValue> optional,
        Constructor<T, TValue> constructor,
        Func<T, TValue> getDefaultValue
    )
    {
        return Iso<T, TValue>.Of(
            getter: source => optional.Get(source) is { IsJust: true } just ? just.Value : getDefaultValue(source),
            constructor: constructor.Construct
        );
    }

    public static Iso<T, TValue> ToIso<T, TValue>(
        this Optional<T, TValue> optional,
        Constructor<T, TValue> constructor,
        Func<TValue> getDefaultValue
    )
    {
        return Iso<T, TValue>.Of(
            getter: source => optional.Get(source) is { IsJust: true } just ? just.Value : getDefaultValue(),
            constructor: constructor.Construct
        );
    }

    public static Iso<T, TValue> ToIso<T, TValue>(
        this Optional<T, TValue> optional,
        Constructor<T, TValue> constructor,
        TValue defaultValue
    )
    {
        return Iso<T, TValue>.Of(
            getter: source => optional.Get(source) is { IsJust: true } just ? just.Value : defaultValue,
            constructor: constructor.Construct
        );
    }
}
