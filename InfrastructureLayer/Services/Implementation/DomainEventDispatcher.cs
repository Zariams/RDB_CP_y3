using System.Threading;
using System.Threading.Tasks;
using DomainLayer.Interfaces.Services;
using DomainLayer.Events;

namespace InfrastructureLayer.Services.Implementation;

public sealed class DomainEventDispatcher : IDomainEventDispatcher
{
	public Task DispatchAsync(IDomainEvent domainEvent, CancellationToken cancellationToken = default)
	{
		// No-op dispatcher; plug in real bus/logging if needed
		return Task.CompletedTask;
	}
}


