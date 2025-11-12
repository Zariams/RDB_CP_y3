using System;

namespace DomainLayer.Events;

public sealed record StudentExpelledEvent(
    int StudentId,
    int GroupId,
    string? Reason,
    DateTime OccurredOn) : IDomainEvent;


