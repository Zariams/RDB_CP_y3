namespace DomainLayer.ValueObjects;

public sealed record StudentRatingEntry(
    int StudentId,
    string FullName,
    string ContextName,
    double AverageMarkHundred,
    string AverageMarkNational,
    int Position);


