namespace Buseon.Infrastructure.Abstractions;

/// <summary>
/// Represents a domain or integration event.
/// </summary>
public interface IMyEvent : IMyMessage, IMyMessageMetadata
{
}
