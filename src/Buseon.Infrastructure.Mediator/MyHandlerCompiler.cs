using System.Linq.Expressions;
using System.Reflection;

namespace Buseon.Infrastructure.Mediator;

public static class MyHandlerCompiler
{
    public static CompiledRequestHandlerDelegate Compile(
        object handler,
        MethodInfo method,
        Type requestType)
    {
        var requestParam = Expression.Parameter(typeof(object), "request");
        var ctParam = Expression.Parameter(typeof(CancellationToken), "ct");

        var handlerConst = Expression.Constant(handler);

        var castRequest = Expression.Convert(requestParam, requestType);

        var call = Expression.Call(
            handlerConst,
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
            requestParam,
            ctParam);

        return lambda.Compile();
    }

    private static async Task<object?> AwaitAsObject<TResult>(Task<TResult> task) =>
        await task.ConfigureAwait(false);
}
