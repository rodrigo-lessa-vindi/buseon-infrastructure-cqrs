# Mediator implementation guide

This guide describes the mediator architecture implemented in this project.
It uses a shared request/response contract for commands and queries, compiles
handler calls when handlers are registered, and composes pipeline behaviors at
dispatch time.

## Contracts

Requests declare their response type. Handlers implement the matching
`IMyRequestHandler<TRequest, TResponse>` contract:

```csharp
public sealed record GetOrder(string OrderId) : IMyRequest<OrderDetails>;

public sealed class GetOrderHandler : IMyRequestHandler<GetOrder, OrderDetails>
{
    public Task<OrderDetails> HandleAsync(
        GetOrder request,
        CancellationToken cancellationToken)
    {
        // Load and return the order.
        throw new NotImplementedException();
    }
}
```

Commands and queries can define more specific domain interfaces, provided they
also satisfy `IMyRequest<TResponse>`. The mediator dispatches both through
`IMyMediator.SendAsync`.

## Register the mediator

Register each request handler and the mediator in the application's service
collection:

```csharp
services.AddMyRequestHandler<GetOrder, OrderDetails, GetOrderHandler>();
services.AddScoped<
    IMyPipelineBehavior<GetOrder, OrderDetails>,
    LoadOrderBehavior>();
services.UseMyMediator();
```

`AddMyRequestHandler` registers the handler as scoped, finds its
`HandleAsync` method, compiles a strongly typed invoker, and adds a dispatcher
registration for that request type. `UseMyMediator` creates a singleton
`MyHandlerRegistry` from the dispatcher registrations and registers
`IMyMediator` and `MyMediator` as scoped services. Call these registration
methods while configuring services, before building the service provider.

## Dispatch lifecycle

```mermaid
sequenceDiagram
    participant App as Application
    participant M as MyMediator
    participant R as MyHandlerRegistry
    participant D as Request dispatcher
    participant B as Pipeline behaviors
    participant H as Request handler

    Note over App,R: Service setup compiles handler invoker and records dispatcher
    App->>M: SendAsync<GetOrder>(request, cancellationToken)
    M->>R: Get(request.GetType())
    R-->>M: Dispatcher for runtime request type
    M->>D: DispatchAsync(provider, request, cancellationToken)
    D->>D: Resolve handler and matching behaviors from current scope
    D->>B: Invoke outer behavior
    B->>B: Before logic; call next
    B->>H: Invoke compiled handler delegate
    H-->>B: Task<OrderDetails>
    B->>B: After logic while unwinding
    B-->>D: Response
    D-->>M: Response
    M-->>App: Typed response
```

At send time, the mediator uses the request's runtime type for a dictionary
lookup. The registry returns its prebuilt dispatcher. The dispatcher resolves
the scoped handler and matching behaviors from the current `IServiceProvider`,
then invokes the compiled handler delegate. The mediator awaits the dispatch and
returns the typed response. A request without a registered dispatcher causes an
`InvalidOperationException`.

## Pipeline behavior order

Implement `IMyPipelineBehavior<TRequest, TResponse>` to run logic around the
handler:

```csharp
public sealed class LoadOrderBehavior : IMyPipelineBehavior<GetOrder, OrderDetails>
{
    public async Task<OrderDetails> HandleAsync(
        GetOrder request,
        MyRequestHandlerDelegate<OrderDetails> next,
        CancellationToken cancellationToken)
    {
        // Before the handler.
        var response = await next();
        // After the handler.
        return response;
    }
}
```

Behaviors are resolved in `IEnumerable<T>` registration order. The dispatcher
wraps them in reverse order, so the first registered behavior runs first before
the handler and last after it. Each behavior must call `next()` to continue the
pipeline; it may also short-circuit by returning a response without calling it.
The cancellation token is passed to the behavior and handler, while the current
`MyRequestHandlerDelegate<TResponse>` takes no arguments.

## Compilation and runtime characteristics

- The handler method is located through reflection during
  `AddMyRequestHandler` service configuration.
- `MyHandlerCompiler` builds and compiles a strongly typed expression delegate
  for the handler call at registration time. It does not use
  `MethodInfo.Invoke` or `Delegate.DynamicInvoke` for each request.
- The registry and dispatcher registrations are reused; each send performs a
  request-type dictionary lookup and a dispatcher call.
- The handler and behavior instances are resolved through the current scoped
  provider on each dispatch, preserving their configured DI lifetimes.
- Pipeline wrapping is assembled for each dispatch, and behaviors are not
  included in the compiled handler delegate.
- Register one handler per request type. The registry builds a dictionary from
  registrations, so duplicate request registrations fail when the registry is
  created.

This design keeps handler invocation strongly typed while allowing handlers
and behaviors to use normal dependency injection and lifetimes.
