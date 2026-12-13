using System.Linq.Expressions;
using System.Reflection;

namespace Buseon.Infrastructure.Mediator;

public static class MyHandlerCompiler
{
    public static CompiledRequestHandlerDelegate Compile(
        Type handlerType,
        MethodInfo method,
        Type requestType)
    {
        ArgumentNullException.ThrowIfNull(handlerType);
        ArgumentNullException.ThrowIfNull(method);
        ArgumentNullException.ThrowIfNull(requestType);

        if (method.IsStatic || !method.DeclaringType!.IsAssignableFrom(handlerType))
            throw new ArgumentException("Handler method must be an instance method on the handler type.", nameof(method));

        if (method.GetParameters() is not [{ ParameterType: var parameterType }, { ParameterType: var tokenType }] ||
            parameterType != requestType || tokenType != typeof(CancellationToken))
            throw new ArgumentException("Handler method must accept the request type and a CancellationToken.", nameof(method));

        var requestParam = Expression.Parameter(typeof(object), "request");
        var handlerParam = Expression.Parameter(typeof(object), "handler");
        var ctParam = Expression.Parameter(typeof(CancellationToken), "ct");

        var castHandler = Expression.Convert(handlerParam, handlerType);
        var castRequest = Expression.Convert(requestParam, requestType);

        var call = Expression.Call(
            castHandler,
            method,
            castRequest,
            ctParam);

        if (!call.Type.IsGenericType || call.Type.GetGenericTypeDefinition() != typeof(Task<>))
            throw new ArgumentException("Handler method must return Task<TResult>.", nameof(method));

        var resultType = call.Type.GetGenericArguments()[0];
        var adaptMethod = typeof(MyHandlerCompiler)
            .GetMethod(nameof(AwaitAsObject), BindingFlags.Static | BindingFlags.NonPublic)!
            .MakeGenericMethod(resultType);
        var castResult = Expression.Call(adaptMethod, call);

        var lambda = Expression.Lambda<CompiledRequestHandlerDelegate>(
            castResult,
            handlerParam,
            requestParam,
            ctParam);

        return lambda.Compile();
    }

    private static async Task<object?> AwaitAsObject<TResult>(Task<TResult> task) =>
        await task.ConfigureAwait(false);
}
