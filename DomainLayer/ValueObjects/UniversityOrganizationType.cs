using System;

namespace DomainLayer.ValueObjects;

public readonly record struct UniversityOrganizationType
{
    public string Value { get; }

    private UniversityOrganizationType(string value) => Value = value;

    public static readonly UniversityOrganizationType Faculty = new("факультет");
    public static readonly UniversityOrganizationType Department = new("кафедра");
    public static readonly UniversityOrganizationType Speciality = new("спеціальність");
    public static readonly UniversityOrganizationType Group = new("група");

    public static UniversityOrganizationType From(string value) =>
        value switch
        {
            "факультет" => Faculty,
            "кафедра" => Department,
            "спеціальність" => Speciality,
            "група" => Group,
            _ => throw new ArgumentOutOfRangeException(nameof(value), value, "Unknown university organization type.")
        };

    public static implicit operator string(UniversityOrganizationType type) => type.Value;

    public override string ToString() => Value;
}



