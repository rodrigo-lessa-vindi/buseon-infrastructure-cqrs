# HTTP request to queued command

This note records the intended boundary between the Web API and the queue:

1. ASP.NET Core middleware reads HTTP-specific data into a scoped request context bundle.
2. The mediator pipeline behavior copies that data onto the incoming API request.
3. The API request handler validates and handles the request, then creates a separate command for the queue.
4. The queue publisher serializes and sends that command. Queue consumers do not need an `HttpContext`.

## Request context setup

Register request context enrichment alongside the mediator and request handlers:

```csharp
services.EnrichRequestContext();
services.UseMyMediator();
services.AddMyRequestHandler<CreateOrderRequest, Unit, CreateOrderRequestHandler>();
```

Add the middleware before endpoint execution so it can populate the scoped bundle before the endpoint calls `SendAsync`:

```csharp
app.UseMiddleware<MyRequestContextMiddleware>();
```

The middleware reads `X-Client-Application`, `X-Idempotency-Key`, `X-Correlation-Key`, and `X-Saga-Process-Key`, plus the remote IP address. It currently rejects the request with `400 Bad Request` if the client application header is missing (except for its Postman fallback).

## API request and handler

The incoming API request is a mediator request and derives from `MyBaseRequest<TResponse>`, which implements `IMyRequestContextProperties`:

```csharp
public sealed class CreateOrderRequest : MyBaseRequest<Unit>
{
    public required string OrderId { get; init; }
    public required string CustomerId { get; init; }
}

public sealed class CreateOrderRequestHandler(
    IOrderQueue queue,
    IOrderValidator validator,
    IClock clock)
    : IMyRequestHandler<CreateOrderRequest, Unit>
{
    public async Task<Unit> HandleAsync(
        CreateOrderRequest request,
        CancellationToken cancellationToken)
    {
        await validator.ValidateAsync(request, cancellationToken);

        var command = new SubmitOrderCommand(
            request.OrderId,
            request.IdempotencyKey,
            null,
            request.CorrelationKey,
            request.SagaProcessKey,
            request.ClientApplication,
            clock,
            request.UserEmail);

        await queue.PublishAsync(command, cancellationToken);
        return Unit.Value;
    }
}
```

`SubmitOrderCommand` here is a concrete application command derived from `MyCommand`. The queue publisher, validator, and concrete command are illustrative application types, not types supplied by this library.

## Why keep the command separate?

`MyRequestContextBehavior` enriches the incoming API request before its handler runs. It does not need to know about `MyCommand` or queue transport. The handler is the boundary that maps validated API data and the relevant context values into a command.

This separation fits the flow: commands can be created by non-HTTP entry points too, and queue consumers can process them without an ASP.NET Core dependency. Copy only context that has a purpose after the request ends. For example, correlation and idempotency keys are useful across the queue boundary; client IP is often only useful for API auditing and may not belong in the command.
