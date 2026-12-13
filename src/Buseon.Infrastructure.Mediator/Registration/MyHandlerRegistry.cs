using Buseon.Infrastructure.Mediator.Abstractions;

namespace Buseon.Infrastructure.Mediator.Registration;

public sealed class MyHandlerRegistry
{
    private readonly IReadOnlyDictionary<Type, MyHandlerRegistration> _handlers;

    public MyHandlerRegistry(IEnumerable<MyHandlerRegistration> registrations)
    {
        _handlers = registrations.ToDictionary(registration => registration.RequestType);
    }

    public IMyRequestDispatcher Get(Type requestType)
    {
        if (_handlers.TryGetValue(requestType, out var registration))
            return registration.Dispatcher;

        throw new InvalidOperationException($"No handler is registered for request type '{requestType.FullName}'.");
    }
}
