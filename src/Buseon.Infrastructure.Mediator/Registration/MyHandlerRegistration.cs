using Buseon.Infrastructure.Mediator.Abstractions;

namespace Buseon.Infrastructure.Mediator.Registration;

public sealed record MyHandlerRegistration(
    Type RequestType,
    IMyRequestDispatcher Dispatcher);
