using MassTransit;
using TravelAgency.Application.Interfaces;

namespace TravelAgency.Infrastructure.Messaging;

public sealed class MassTransitEventBus(IPublishEndpoint publishEndpoint) : IEventBus
{
    public Task PublishAsync<TEvent>(TEvent message, CancellationToken ct = default) where TEvent : class =>
        publishEndpoint.Publish(message, ct);
}
