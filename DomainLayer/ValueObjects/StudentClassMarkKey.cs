namespace DomainLayer.ValueObjects;

public readonly record struct StudentClassMarkKey(int StudentId, int ClassId, byte TryNumber);

