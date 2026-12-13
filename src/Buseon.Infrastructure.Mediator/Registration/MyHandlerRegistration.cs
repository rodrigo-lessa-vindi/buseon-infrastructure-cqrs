namespace Buseon.Infrastructure.Mediator.Registration;

public sealed record MyHandlerRegistration(
    Type RequestType,
    Type HandlerType,
    CompiledRequestHandlerDelegate Invoke);
