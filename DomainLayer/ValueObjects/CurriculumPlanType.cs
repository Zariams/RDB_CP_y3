using System;

namespace DomainLayer.ValueObjects;

public readonly record struct CurriculumPlanType
{
    public string Value { get; }

    private CurriculumPlanType(string value) => Value = value;

    public static readonly CurriculumPlanType IntakeYear = new("рік набору");
    public static readonly CurriculumPlanType Semester = new("семестр");
    public static readonly CurriculumPlanType Speciality = new("спеціальність");
    public static readonly CurriculumPlanType Discipline = new("дисципліна");

    public static CurriculumPlanType From(string value) =>
        value switch
        {
            "рік набору" => IntakeYear,
            "семестр" => Semester,
            "спеціальність" => Speciality,
            "дисципліна" => Discipline,
            _ => throw new ArgumentOutOfRangeException(nameof(value), value, "Unknown curriculum plan type.")
        };

    public static implicit operator string(CurriculumPlanType type) => type.Value;

    public override string ToString() => Value;
}

