using Buseon.Infrastructure.Mediator.Abstractions;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.DependencyInjection;

namespace Buseon.Infrastructure.Mediator.Registration;

public static class MediatorCollectionExtensions
{
    public static void UseMyMediator(this IServiceCollection services)
    {
        services.TryAddScoped<MyHandlerRegistry>();
        services.TryAddScoped<MyMediator>();
        services.TryAddScoped<Buseon.Infrastructure.Abstractions.IMyMediator>(sp => sp.GetRequiredService<MyMediator>());
        services.AddScoped(typeof(IMyRequestDispatcher<,>), typeof(MyRequestDispatcher<,>));

        //services.AddScoped(typeof(IPipelineBehavior<,>), typeof(ValidationBehavior<,>));
        //services.AddScoped(typeof(IPipelineBehavior<,>), typeof(LoggingBehavior<,>));
    }
}
