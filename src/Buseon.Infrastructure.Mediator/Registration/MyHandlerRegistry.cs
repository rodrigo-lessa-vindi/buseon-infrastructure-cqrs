using Buseon.Infrastructure.Abstractions;

namespace Buseon.Infrastructure.Mediator.Registration;

public sealed class MyHandlerRegistry
{
    private readonly Dictionary<Type, MyHandlerRegistration> _handlers = new();

    public MyHandlerRegistry()
    {
    }

    public MyHandlerRegistry(IEnumerable<MyHandlerRegistration> registrations)
    {
        foreach (var registration in registrations)
            Register(registration);
    }

    public void Register(MyHandlerRegistration registration)
    {
        _handlers[registration.RequestType] = registration;
    }

    public MyHandlerRegistration Get(Type requestType)
    {
        return _handlers[requestType];
    }
}
