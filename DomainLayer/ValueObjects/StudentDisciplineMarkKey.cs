namespace DomainLayer.ValueObjects;

public readonly record struct StudentDisciplineMarkKey(int StudentId, int DisciplineId, byte TryNumber);

