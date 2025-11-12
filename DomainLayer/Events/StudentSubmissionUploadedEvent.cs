using System;
using DomainLayer.Entities;

namespace DomainLayer.Events;

public sealed record StudentSubmissionUploadedEvent(
    StudentSubmission Submission,
    DateTime OccurredOn) : IDomainEvent;


