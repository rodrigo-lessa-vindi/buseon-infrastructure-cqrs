namespace Buseon.Infrastructure.Abstractions;

/// <summary>
/// Represents a command that changes system state.
/// </summary>
public interface IMyCommand : IMyRequest<Unit>, IMyMessageMetadata
{
}
