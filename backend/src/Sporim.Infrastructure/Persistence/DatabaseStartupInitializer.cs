using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Sporim.Domain.Analytics;
using Sporim.Domain.IdentityWallet;
using Sporim.Domain.IdentityWallet.Enums;
using Sporim.Domain.IdentityWallet.Repositories;
using Sporim.Domain.IdentityWallet.ValueObjects;
using Sporim.Domain.Primitives;
using Sporim.Domain.Primitives.Ids;
using Sporim.Infrastructure.Options;

namespace Sporim.Infrastructure.Persistence;

public static class DatabaseStartupInitializer
{
    public static async Task ApplyMigrationsAsync(
        IServiceProvider services,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(services);

        using var scope = services.CreateScope();
        var sp = scope.ServiceProvider;
        var logger = sp.GetService<ILoggerFactory>()?.CreateLogger("DatabaseStartupInitializer");
        var dbContext = sp.GetRequiredService<SporimDbContext>();

        await dbContext.Database.MigrateAsync(cancellationToken);
        logger?.LogInformation("DatabaseStartupInitializer: EF Core migrations applied.");
    }

    public static async Task EnsureBootstrapAdminAsync(
        IServiceProvider services,
        BootstrapAdminOptions options,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(options);

        if (!options.Enabled)
        {
            return;
        }

        var emailResult = EmailAddress.Create(options.Email);
        if (emailResult.IsFailure)
        {
            throw new InvalidOperationException(
                $"BootstrapAdmin:Email некорректен: {emailResult.Error!.Message}");
        }

        var usernameResult = Username.Create(options.Username);
        if (usernameResult.IsFailure)
        {
            throw new InvalidOperationException(
                $"BootstrapAdmin:Username некорректен: {usernameResult.Error!.Message}");
        }

        var displayNameRaw = string.IsNullOrWhiteSpace(options.DisplayName)
            ? "Администратор СПОРИМ"
            : options.DisplayName;
        var displayNameResult = DisplayName.Create(displayNameRaw);
        if (displayNameResult.IsFailure)
        {
            throw new InvalidOperationException(
                $"BootstrapAdmin:DisplayName некорректен: {displayNameResult.Error!.Message}");
        }

        using var scope = services.CreateScope();
        var sp = scope.ServiceProvider;
        var logger = sp.GetService<ILoggerFactory>()?.CreateLogger("DatabaseStartupInitializer");
        var userRepository = sp.GetRequiredService<IUserRepository>();
        var walletRepository = sp.GetRequiredService<IWalletRepository>();
        var userStatsRepository = sp.GetRequiredService<IUserStatsRepository>();
        var dbContext = sp.GetRequiredService<SporimDbContext>();
        var now = sp.GetRequiredService<IDateTimeProvider>().UtcNow;

        var existingByEmail = await userRepository.GetByEmailAsync(emailResult.Value, cancellationToken);
        var existingByUsername = await userRepository.GetByUsernameAsync(usernameResult.Value, cancellationToken);
        if (existingByEmail is not null || existingByUsername is not null)
        {
            logger?.LogInformation("DatabaseStartupInitializer: bootstrap admin already exists, skipping.");
            return;
        }

        var userId = UserId.New();
        var adminResult = User.RegisterWithEmail(
            id: userId,
            username: usernameResult.Value,
            displayName: displayNameResult.Value,
            email: emailResult.Value,
            utcNow: now,
            role: UserRole.Admin);

        if (adminResult.IsFailure)
        {
            throw new InvalidOperationException(
                $"Не удалось создать начального администратора: {adminResult.Error!.Message}");
        }

        await userRepository.AddAsync(adminResult.Value, cancellationToken);
        await walletRepository.AddAsync(Wallet.CreateWithWelcomeBonus(userId, now).Value, cancellationToken);
        await userStatsRepository.AddAsync(UserStats.CreateInitial(userId, now).Value, cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken);

        logger?.LogInformation(
            "DatabaseStartupInitializer: created bootstrap admin '{Username}' ({Email}).",
            usernameResult.Value.Value,
            emailResult.Value.Value);
    }
}
