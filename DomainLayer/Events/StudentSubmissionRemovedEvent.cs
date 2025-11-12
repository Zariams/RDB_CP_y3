using System;

namespace DomainLayer.Events;

public sealed record StudentSubmissionRemovedEvent(
    int SubmissionId,
    int StudentId,
    int ClassId,
    DateTime OccurredOn) : IDomainEvent;


