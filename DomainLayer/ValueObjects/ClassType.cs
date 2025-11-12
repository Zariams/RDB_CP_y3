using System;

namespace DomainLayer.ValueObjects;

public readonly record struct ClassType
{
    public string Value { get; }

    private ClassType(string value) => Value = value;

    public static readonly ClassType Lecture = new("лекція");
    public static readonly ClassType Practice = new("практика");
    public static readonly ClassType Seminar = new("семінар");
    public static readonly ClassType Test = new("тест");
    public static readonly ClassType ModuleControl = new("мкр");

    public static ClassType From(string value) =>
        value switch
        {
            "лекція" => Lecture,
            "практика" => Practice,
            "семінар" => Seminar,
            "тест" => Test,
            "мкр" => ModuleControl,
            _ => throw new ArgumentOutOfRangeException(nameof(value), value, "Unknown class type.")
        };

    public static implicit operator string(ClassType type) => type.Value;

    public override string ToString() => Value;
}

