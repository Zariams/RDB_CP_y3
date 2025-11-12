using System;

namespace DomainLayer.ValueObjects;

public readonly record struct SubmissionType
{
    public string Value { get; }

    private SubmissionType(string value) => Value = value;

    public static readonly SubmissionType File = new("File");
    public static readonly SubmissionType Text = new("Text");

    public static SubmissionType From(string value) =>
        value switch
        {
            "File" => File,
            "Text" => Text,
            _ => throw new ArgumentOutOfRangeException(nameof(value), value, "Unknown submission type.")
        };

    public static implicit operator string(SubmissionType type) => type.Value;

    public override string ToString() => Value;
}

