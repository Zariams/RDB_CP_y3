using System;

namespace DomainLayer.Events;

public sealed record StudentEnrolledEvent(
    int StudentId,
    int GroupId,
    DateTime OccurredOn) : IDomainEvent;


