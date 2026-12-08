using Eagle.Contracts.Events;

namespace Eagle.Api.Messaging.Interfaces
{
    public interface IOrderEventPublisher
    {
        Task PublishAsync(OrderCreatedEvent message, CancellationToken cancellationToken = default);
    }
}
