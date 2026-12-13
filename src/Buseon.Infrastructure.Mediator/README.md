# My Mediator

`MyMediator` dispatches `IMyRequest<TResponse>` messages to registered
`IMyRequestHandler<TRequest, TResponse>` implementations. Commands and queries
use the same request contract and can be sent through `IMyMediator.SendAsync`.

## Registration and dispatch

Register the mediator and each request handler with the service collection:

```csharp
services.AddMyRequestHandler<MyRequest, MyResponse, MyRequestHandler>();
services.UseMyMediator();
```

`AddMyRequestHandler` compiles a strongly typed handler invoker during
registration and adds a dispatcher for the request type. `UseMyMediator` builds
a singleton registry from those registrations and registers the mediator as a
scoped service.

When `SendAsync` is called, the mediator looks up the dispatcher using the
request's runtime type. The dispatcher resolves the handler from the current
scope, then invokes it through the compiled delegate. Missing registrations
raise an `InvalidOperationException`.

## Mediator and behavior flow

```mermaid
sequenceDiagram
    participant App as Application
    participant M as MyMediator
    participant R as Handler registry
    participant D as Request dispatcher
    participant B as Pipeline behaviors
    participant H as Request handler

    Note over R,D: At registration, compile handler invoker and register dispatcher
    App->>M: SendAsync(request)
    M->>R: Get(request runtime type)
    R-->>M: Dispatcher
    M->>D: Dispatch(request, scoped IServiceProvider)
    D->>D: Resolve scoped handler and behaviors
    D->>B: Invoke outer behavior
    B->>B: Run before logic
    B->>B: Call next behavior (if registered)
    B->>H: Call handler via compiled invoker
    H-->>B: Response
    B->>B: Run after logic while unwinding
    B-->>D: Response
    D-->>M: Response
    M-->>App: Typed response
```

## Pipeline behaviors

Behaviors registered for a request and response type wrap the handler for each
dispatch. They execute in registration order on the way in and unwind in reverse
order on the way out:

```csharp
services.AddScoped<
    IMyPipelineBehavior<MyRequest, MyResponse>,
    MyBehavior>();
```

The compiled handler invoker is cached at registration time. Handler and
behavior instances are resolved through `IServiceProvider` for each dispatch,
so their configured DI lifetimes apply.
