using System.Reflection;
using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using Sporim.Application.Abstractions.Messaging;
using Sporim.Domain.Analytics.Policies;
using Sporim.Domain.Predictions;
using Sporim.Domain.Resolution.Policies;
using Sporim.Domain.Resolution.Services;

namespace Sporim.Application;

public static class DependencyInjection
{
    private static readonly Type[] HandlerOpenInterfaces =
    [
        typeof(ICommandHandler<>),
        typeof(ICommandHandler<,>),
        typeof(IQueryHandler<,>),
        typeof(IDomainEventHandler<>)
    ];

    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        var assembly = typeof(DependencyInjection).Assembly;
        services.AddValidatorsFromAssembly(assembly, includeInternalTypes: true);
        RegisterHandlers(services, assembly);

        // Domain services
        services.AddSingleton<PredictionPlacementService>();
        services.AddSingleton<PredictionCancellationService>();
        services.AddSingleton<EventModerationService>();
        services.AddSingleton<EventResolutionService>();
        services.AddSingleton<EventSettlementService>();
        services.AddSingleton<EventRefundService>();

        // Domain policies
        services.AddSingleton<IRankPolicy, DefaultRankPolicy>();
        services.AddSingleton<IPayoutPolicy, LockedCoefficientPayoutPolicy>();

        return services;
    }

    private static void RegisterHandlers(IServiceCollection services, Assembly assembly)
    {
        var handlerTypes = assembly
            .GetTypes()
            .Where(t => t is { IsClass: true, IsAbstract: false, IsGenericTypeDefinition: false });

        foreach (var implementationType in handlerTypes)
        {
            var matchedInterfaces = implementationType
                .GetInterfaces()
                .Where(i => i.IsGenericType && HandlerOpenInterfaces.Contains(i.GetGenericTypeDefinition()));

            foreach (var serviceType in matchedInterfaces)
            {
                services.AddScoped(serviceType, implementationType);
            }
        }
    }
}
