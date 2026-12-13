using System.Linq.Expressions;
using System.Reflection;

namespace Buseon.Infrastructure.Mediator;

public static class MyHandlerCompiler
{
    public static CompiledRequestHandlerDelegate<THandler, TRequest, TResponse> Compile<THandler, TRequest, TResponse>(
        MethodInfo method)
    {
        ArgumentNullException.ThrowIfNull(method);

        if (method.IsStatic || !method.DeclaringType!.IsAssignableFrom(typeof(THandler)))
            throw new ArgumentException("Handler method must be an instance method on the handler type.", nameof(method));

        if (method.GetParameters() is not [{ ParameterType: var parameterType }, { ParameterType: var tokenType }] ||
            parameterType != typeof(TRequest) || tokenType != typeof(CancellationToken))
            throw new ArgumentException("Handler method must accept the request type and a CancellationToken.", nameof(method));

        var requestParam = Expression.Parameter(typeof(TRequest), "request");
        var handlerParam = Expression.Parameter(typeof(THandler), "handler");
        var ctParam = Expression.Parameter(typeof(CancellationToken), "ct");

        var call = Expression.Call(
            handlerParam,
            method,
            requestParam,
            ctParam);

        if (call.Type != typeof(Task<TResponse>))
            throw new ArgumentException($"Handler method must return Task<{typeof(TResponse).Name}>.", nameof(method));

        var lambda = Expression.Lambda<CompiledRequestHandlerDelegate<THandler, TRequest, TResponse>>(
            call,
            handlerParam,
            requestParam,
            ctParam);

        return lambda.Compile();
    }
}
