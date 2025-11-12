using System.Threading;
using System.Threading.Tasks;
using DomainLayer.Events;

namespace DomainLayer.Interfaces.Services;

public interface IDomainEventDispatcher
{
    Task DispatchAsync(IDomainEvent domainEvent, CancellationToken cancellationToken = default);
}

