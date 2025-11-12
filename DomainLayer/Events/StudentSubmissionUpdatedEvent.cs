using System;
using DomainLayer.Entities;

namespace DomainLayer.Events;

public sealed record StudentSubmissionUpdatedEvent(
    StudentSubmission Submission,
    DateTime OccurredOn) : IDomainEvent;


