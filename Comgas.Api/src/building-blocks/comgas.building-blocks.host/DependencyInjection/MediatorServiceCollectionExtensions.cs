using System.Reflection;
using Comgas.BuildingBlocks.Application.Behaviors;
using Comgas.BuildingBlocks.Application.Messaging;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Comgas.BuildingBlocks.Host.DependencyInjection;

public static class MediatorServiceCollectionExtensions
{
    private static readonly Type[] SingleHandlerInterfaces = [typeof(ICommandHandler<>), typeof(ICommandHandler<,>), typeof(IQueryHandler<,>)];

    /// <summary>
    /// Registra el mediator, el LoggingBehavior y todos los handlers de los ensamblados indicados. Un command o una
    /// query con dos handlers es un error de configuración y se detecta al arrancar.
    /// </summary>
    public static IServiceCollection AddComgasMediator(this IServiceCollection services, params Assembly[] assemblies)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(assemblies);

        services.TryAddScoped<Mediator>();
        services.TryAddScoped<ICommandSender>(provider => provider.GetRequiredService<Mediator>());
        services.TryAddScoped<IQuerySender>(provider => provider.GetRequiredService<Mediator>());
        services.TryAddScoped<IDomainEventDispatcher>(provider => provider.GetRequiredService<Mediator>());
        services.TryAddEnumerable(ServiceDescriptor.Scoped<IPipelineBehavior, LoggingBehavior>());

        foreach (var handlerType in assemblies.Distinct().SelectMany(assembly => assembly.GetTypes()).Where(IsConcreteClass))
        {
            foreach (var handlerInterface in handlerType.GetInterfaces().Where(IsHandlerInterface))
            {
                var isSingleHandler = SingleHandlerInterfaces.Contains(handlerInterface.GetGenericTypeDefinition());
                if (isSingleHandler && services.Any(descriptor => descriptor.ServiceType == handlerInterface))
                {
                    throw new InvalidOperationException(
                        $"{handlerInterface.GetGenericArguments()[0].Name} has more than one handler.");
                }

                services.AddScoped(handlerInterface, handlerType);
            }
        }

        return services;
    }

    /// <summary>
    /// Añade el IdempotencyBehavior después del LoggingBehavior. Necesita un IIdempotencyStore registrado.
    /// </summary>
    public static IServiceCollection AddComgasIdempotency(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);
        services.TryAddEnumerable(ServiceDescriptor.Scoped<IPipelineBehavior, IdempotencyBehavior>());
        return services;
    }

    private static bool IsConcreteClass(Type type) => type is { IsClass: true, IsAbstract: false, IsGenericTypeDefinition: false };

    private static bool IsHandlerInterface(Type type) =>
        type.IsGenericType &&
        (SingleHandlerInterfaces.Contains(type.GetGenericTypeDefinition()) || type.GetGenericTypeDefinition() == typeof(IDomainEventHandler<>));
}
