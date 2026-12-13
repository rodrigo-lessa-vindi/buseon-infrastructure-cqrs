namespace Buseon.Infrastructure.Abstractions;

/// <summary>A request handled by one application handler.</summary>
public interface IMyRequest<out TResponse> : IMyMessage
{
}

/// <summary>Result type used by commands that do not return application data.</summary>
public readonly record struct Unit
{
    public static Unit Value => default;
}
