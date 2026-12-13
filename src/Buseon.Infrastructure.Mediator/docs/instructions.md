# Mediator pattern in c# with compile handler

To build a fast custom Mediator in C#, avoid MethodInfo.Invoke or Delegate.DynamicInvoke on every request. Instead, resolve and compile a strongly typed delegate once per (TRequest, TResponse) / handler pair, cache it in a ConcurrentDictionary, and invoke it with near-direct-call overhead.

## Core Building Blocks

*1 - Request & Handler Contracts:* Define IRequest<TResponse> (and non-generic IRequest if needed) plus IRequestHandler<TRequest, TResponse>.

*2 - Compiled Handler Cache:* Use System.Linq.Expressions to build a Func<object, object, CancellationToken, Task<object>> wrapper around the concrete IRequestHandler<TRequest, TResponse>.Handle(...) call, then cache it in a ConcurrentDictionary<Type, Func<...>>.

*3 - Pipeline Behaviors* (Optional): Define IPipelineBehavior<TRequest, TResponse> and compose handlers around a RequestHandlerDelegate<TResponse> chain—ideally compiling or caching the pipeline chain per request type rather than rebuilding reflection trees on every call.

*4 - DI Registration:* Register IMediator, open-generic IRequestHandler<,>, and IPipelineBehavior<,> in IServiceCollection (e.g., via assembly scanning).

## Minimal High-Speed Implementation

``` C#
using System.Collections.Concurrent;
using System.Linq.Expressions;
using Microsoft.Extensions.DependencyInjection;

public interface IRequest<TResponse> { }

public interface IRequestHandler<in TRequest, TResponse>
    where TRequest : IRequest<TResponse>
{
    Task<TResponse> Handle(TRequest request, CancellationToken cancellationToken);
}

public interface IMediator
{
    Task<TResponse> Send<TResponse>(IRequest<TResponse> request, CancellationToken cancellationToken = default);
}

public sealed class CompiledMediator(IServiceProvider serviceProvider) : IMediator
{
    private static readonly ConcurrentDictionary<Type, Func<IServiceProvider, object, CancellationToken, object>> HandlerExecutors = new();

    public Task<TResponse> Send<TResponse>(IRequest<TResponse> request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var requestType = request.GetType();
        var executor = HandlerExecutors.GetOrAdd(requestType, static reqType => CreateExecutor<TResponse>(reqType));

        return (Task<TResponse>)executor(serviceProvider, request, cancellationToken);
    }

    private static Func<IServiceProvider, object, CancellationToken, object> CreateExecutor<TResponse>(Type requestType)
    {
        var handlerInterfaceType = typeof(IRequestHandler<,>).MakeGenericType(requestType, typeof(TResponse));
        var handleMethod = handlerInterfaceType.GetMethod(nameof(IRequestHandler<IRequest<TResponse>, TResponse>.Handle))
            ?? throw new InvalidOperationException($"Handle method not found on {handlerInterfaceType.Name}.");

        // Parameters: (IServiceProvider sp, object req, CancellationToken ct)
        var spParam = Expression.Parameter(typeof(IServiceProvider), "sp");
        var reqParam = Expression.Parameter(typeof(object), "req");
        var ctParam = Expression.Parameter(typeof(CancellationToken), "ct");

        // var handler = sp.GetRequiredService<IRequestHandler<TConcreteRequest, TResponse>>();
        var getRequiredServiceMethod = typeof(ServiceProviderServiceExtensions)
            .GetMethod(nameof(ServiceProviderServiceExtensions.GetRequiredService), 1, [typeof(IServiceProvider)])!
            .MakeGenericMethod(handlerInterfaceType);

        var handlerExpr = Expression.Call(null, getRequiredServiceMethod, spParam);
        var typedReqExpr = Expression.Convert(reqParam, requestType);

        // handler.Handle((TConcreteRequest)req, ct)
        var taskOfTResponseExpr = Expression.Call(handlerExpr, handleMethod, typedReqExpr, ctParam);

        // Box Task<TResponse> to object so the cached delegate signature stays uniform
        var boxedTaskExpr = Expression.Convert(taskOfTResponseExpr, typeof(object));

        return Expression.Lambda<Func<IServiceProvider, object, CancellationToken, object>>(
            boxedTaskExpr,
            spParam,
            reqParam,
            ctParam
        ).Compile();
    }
}
```

## Performance & Design Tips

- Cache per concrete request type: request.GetType() as the dictionary key ensures polymorphic or wrapper calls still hit the compiled delegate for the runtime request type.

- Watch out for value-type boxing: Expression.Convert(taskOfTResponseExpr, typeof(object)) returns a Task<TResponse> reference (which is already a class), avoiding boxing of TResponse itself until the task completes.

- Pre-warm at startup (AOT / cold-start friendly): Call CreateExecutor during startup for discovered request types if you want zero first-request compilation latency, and keep NativeAOT constraints in mind when using Expression.Compile().

- Add pipeline behaviors cleanly: Wrap taskOfTResponseExpr inside nested IPipelineBehavior<TRequest, TResponse> calls when building the expression tree so middleware runs at compiled speed too.