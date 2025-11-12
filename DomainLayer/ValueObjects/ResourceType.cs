using System;

namespace DomainLayer.ValueObjects;

public readonly record struct ResourceType
{
    public string Value { get; }

    private ResourceType(string value) => Value = value;

    public static readonly ResourceType File = new("File");
    public static readonly ResourceType Link = new("Link");

    public static ResourceType From(string value) =>
        value switch
        {
            "File" => File,
            "Link" => Link,
            _ => throw new ArgumentOutOfRangeException(nameof(value), value, "Unknown resource type.")
        };

    public static implicit operator string(ResourceType type) => type.Value;

    public override string ToString() => Value;
}

