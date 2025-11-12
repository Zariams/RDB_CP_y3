using System;
using DomainLayer.Entities;

namespace DomainLayer.Events;

public sealed record ClassResourceAttachedEvent(
    ClassResource Resource,
    DateTime OccurredOn) : IDomainEvent;


