using System;

namespace DomainLayer.Events;

public sealed record DisciplineDeletedEvent(
    int DisciplineId,
    string DisciplineName,
    DateTime OccurredOn) : IDomainEvent;


