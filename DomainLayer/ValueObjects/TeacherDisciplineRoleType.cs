using System;

namespace DomainLayer.ValueObjects;

public readonly record struct TeacherDisciplineRoleType
{
    public string Value { get; }

    private TeacherDisciplineRoleType(string value) => Value = value;

    public static readonly TeacherDisciplineRoleType Lecturer = new("лектор");
    public static readonly TeacherDisciplineRoleType Practitioner = new("практик");
    public static readonly TeacherDisciplineRoleType Assistant = new("асистент лектора");

    public static TeacherDisciplineRoleType From(string value) =>
        value switch
        {
            "лектор" => Lecturer,
            "практик" => Practitioner,
            "асистент лектора" => Assistant,
            _ => throw new ArgumentOutOfRangeException(nameof(value), value, "Unknown teacher role.")
        };

    public static implicit operator string(TeacherDisciplineRoleType role) => role.Value;

    public override string ToString() => Value;
}

