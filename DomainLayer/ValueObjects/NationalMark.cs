using System;

namespace DomainLayer.ValueObjects;

public readonly record struct NationalMark
{
    public string Value { get; }

    private NationalMark(string value) => Value = value;

    public static readonly NationalMark Excellent = new("Відмінно");
    public static readonly NationalMark Good = new("Добре");
    public static readonly NationalMark Satisfactory = new("Задовільно");
    public static readonly NationalMark Unsatisfactory = new("Незадовільно");
    public static readonly NationalMark Passed = new("Зараховано");
    public static readonly NationalMark NotPassed = new("Незараховано");

    public static NationalMark From(string value) =>
        value switch
        {
            "Відмінно" => Excellent,
            "Добре" => Good,
            "Задовільно" => Satisfactory,
            "Незадовільно" => Unsatisfactory,
            "Зараховано" => Passed,
            "Незараховано" => NotPassed,
            _ => throw new ArgumentOutOfRangeException(nameof(value), value, "Unknown national mark.")
        };

    public static implicit operator string(NationalMark mark) => mark.Value;

    public override string ToString() => Value;
}

