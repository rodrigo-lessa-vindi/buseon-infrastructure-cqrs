using Buseon.Infrastructure.Abstractions;

namespace Buseon.Infrastructure.Mediator.Registration;

public sealed class MyHandlerRegistry
{
    private readonly Dictionary<Type, CompiledRequestHandlerDelegate> _handlers = new();

    public void Register(Type requestType, CompiledRequestHandlerDelegate handler)
    {
        _handlers[requestType] = handler;
    }

    public CompiledRequestHandlerDelegate Get(Type requestType)
    {
        return _handlers[requestType];
    }
}