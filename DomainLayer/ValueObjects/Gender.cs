using System;

namespace DomainLayer.ValueObjects;

public readonly record struct Gender
{
    public string Value { get; }

    private Gender(string value) => Value = value;

    public static readonly Gender Male = new("чол.");
    public static readonly Gender Female = new("жін.");

    public static Gender From(string value) =>
        value switch
        {
            "чол." => Male,
            "жін." => Female,
            _ => throw new ArgumentOutOfRangeException(nameof(value), value, "Unknown gender.")
        };

    public static implicit operator string(Gender gender) => gender.Value;

    public override string ToString() => Value;
}

