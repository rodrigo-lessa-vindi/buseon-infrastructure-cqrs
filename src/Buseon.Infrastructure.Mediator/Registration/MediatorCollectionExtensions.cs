using Buseon.Infrastructure.Abstractions;
using Buseon.Infrastructure.Mediator.Abstractions;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.DependencyInjection;

namespace Buseon.Infrastructure.Mediator.Registration;

public static class MediatorCollectionExtensions
{
    public static void UseMyMediator(this IServiceCollection services)
    {
        services.TryAddSingleton<MyHandlerRegistry>(sp =>
            new MyHandlerRegistry(sp.GetServices<MyHandlerRegistration>()));
        services.TryAddScoped<MyMediator>();
        services.TryAddScoped<Buseon.Infrastructure.Abstractions.IMyMediator>(sp => sp.GetRequiredService<MyMediator>());
        services.AddScoped(typeof(IMyRequestDispatcher<,>), typeof(MyRequestDispatcher<,>));

        //services.AddScoped(typeof(IPipelineBehavior<,>), typeof(ValidationBehavior<,>));
        //services.AddScoped(typeof(IPipelineBehavior<,>), typeof(LoggingBehavior<,>));
    }

    public static IServiceCollection AddMyRequestHandler<TRequest, TResponse, THandler>(
        this IServiceCollection services)
        where TRequest : IMyRequest<TResponse>
        where THandler : class, IMyRequestHandler<TRequest, TResponse>
    {
        services.TryAddScoped<THandler>();

        var method = typeof(THandler).GetMethod(
            nameof(IMyRequestHandler<TRequest, TResponse>.HandleAsync),
            [typeof(TRequest), typeof(CancellationToken)])
            ?? throw new InvalidOperationException(
                $"Could not find HandleAsync on handler {typeof(THandler).FullName}.");

        services.AddSingleton(new MyHandlerRegistration(
            typeof(TRequest),
            typeof(THandler),
            MyHandlerCompiler.Compile(typeof(THandler), method, typeof(TRequest))));

        return services;
    }
}
