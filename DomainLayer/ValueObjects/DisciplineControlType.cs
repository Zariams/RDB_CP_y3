using System;

namespace DomainLayer.ValueObjects;

public readonly record struct DisciplineControlType
{
    public string Value { get; }

    private DisciplineControlType(string value) => Value = value;

    public static readonly DisciplineControlType PassFail = new("залік");
    public static readonly DisciplineControlType DifferentiatedPass = new("діф. залік");
    public static readonly DisciplineControlType Exam = new("екзамен");

    public static DisciplineControlType From(string value) =>
        value switch
        {
            "залік" => PassFail,
            "діф. залік" => DifferentiatedPass,
            "екзамен" => Exam,
            _ => throw new ArgumentOutOfRangeException(nameof(value), value, "Unknown discipline control type.")
        };

    public static implicit operator string(DisciplineControlType type) => type.Value;

    public override string ToString() => Value;
}


