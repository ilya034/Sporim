using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using Sporim.Domain.Analytics.Policies;
using Sporim.Domain.Predictions;
using Sporim.Domain.Resolution.Policies;
using Sporim.Domain.Resolution.Services;

namespace Sporim.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.AddValidatorsFromAssembly(typeof(DependencyInjection).Assembly, includeInternalTypes: true);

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
}
