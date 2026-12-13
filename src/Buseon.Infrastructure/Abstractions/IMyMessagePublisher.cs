namespace Buseon.Infrastructure.Abstractions;

/// <summary>Publishes messages to an external transport such as RabbitMQ.</summary>
public interface IMyMessagePublisher
{
    Task PublishAsync<TMessage>(TMessage message, CancellationToken cancellationToken = default)
        where TMessage : IMyMessage;
}
