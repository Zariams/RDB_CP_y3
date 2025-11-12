using System.Threading;
using System.Threading.Tasks;
using DomainLayer.Events;

namespace DomainLayer.Interfaces.Services;

public interface IDomainEventHandler<in TEvent> where TEvent : IDomainEvent
{
    Task HandleAsync(TEvent domainEvent, CancellationToken cancellationToken = default);
}

