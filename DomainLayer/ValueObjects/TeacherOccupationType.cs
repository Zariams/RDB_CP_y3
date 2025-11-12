using System;

namespace DomainLayer.ValueObjects;

public readonly record struct TeacherOccupationType
{
    public string Value { get; }

    private TeacherOccupationType(string value) => Value = value;

    public static readonly TeacherOccupationType Docent = new("доцент");
    public static readonly TeacherOccupationType Professor = new("професор");
    public static readonly TeacherOccupationType SeniorLecturer = new("ст. викл.");
    public static readonly TeacherOccupationType Lecturer = new("викл.");
    public static readonly TeacherOccupationType Head = new("завідувач");
    public static readonly TeacherOccupationType Curator = new("куратор");
    public static readonly TeacherOccupationType CandidateOfTechnicalSciences = new("к.т.н.");
    public static readonly TeacherOccupationType CandidateOfPedagogicalSciences = new("к.пед.н.");
    public static readonly TeacherOccupationType DeputyDean = new("заст. дек.");
    public static readonly TeacherOccupationType DoctorOfTechnicalSciences = new("д.т.н.");
    public static readonly TeacherOccupationType Assistant = new("асистент");

    public static TeacherOccupationType From(string value) =>
        value switch
        {
            "доцент" => Docent,
            "професор" => Professor,
            "ст. викл." => SeniorLecturer,
            "викл." => Lecturer,
            "завідувач" => Head,
            "куратор" => Curator,
            "к.т.н." => CandidateOfTechnicalSciences,
            "к.пед.н." => CandidateOfPedagogicalSciences,
            "заст. дек." => DeputyDean,
            "д.т.н." => DoctorOfTechnicalSciences,
            "асистент" => Assistant,
            _ => throw new ArgumentOutOfRangeException(nameof(value), value, "Unknown occupation type.")
        };

    public static implicit operator string(TeacherOccupationType occupationType) => occupationType.Value;

    public override string ToString() => Value;
}

