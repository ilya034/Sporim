using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Sporim.Domain.Analytics;
using Sporim.Domain.Events;
using Sporim.Domain.Events.Enums;
using Sporim.Domain.Events.Repositories;
using Sporim.Domain.Events.ValueObjects;
using Sporim.Domain.IdentityWallet;
using Sporim.Domain.IdentityWallet.Enums;
using Sporim.Domain.IdentityWallet.Repositories;
using Sporim.Domain.IdentityWallet.ValueObjects;
using Sporim.Domain.Primitives;
using Sporim.Domain.Primitives.Ids;
using DomainEventId = Sporim.Domain.Primitives.Ids.EventId;

namespace Sporim.Infrastructure.Persistence;

public static class DevDatabaseSeeder
{
    public static async Task MigrateAndSeedAsync(IServiceProvider services, CancellationToken cancellationToken = default)
    {
        await DatabaseStartupInitializer.ApplyMigrationsAsync(services, cancellationToken);
        await SeedAsync(services, cancellationToken);
    }

    public static async Task SeedAsync(IServiceProvider services, CancellationToken cancellationToken = default)
    {
        using var scope = services.CreateScope();
        var sp = scope.ServiceProvider;
        var logger = sp.GetService<ILoggerFactory>()?.CreateLogger("DevDatabaseSeeder");
        var dbContext = sp.GetRequiredService<SporimDbContext>();

        if (await dbContext.Users.AsNoTracking().AnyAsync(cancellationToken))
        {
            return;
        }

        var now = sp.GetRequiredService<IDateTimeProvider>().UtcNow;
        var userRepository = sp.GetRequiredService<IUserRepository>();
        var walletRepository = sp.GetRequiredService<IWalletRepository>();
        var userStatsRepository = sp.GetRequiredService<IUserStatsRepository>();
        var eventRepository = sp.GetRequiredService<IEventRepository>();

        var moderatorId = new UserId(Guid.Parse("44444444-4444-4444-4444-444444444444"));
        var adminId = new UserId(Guid.Parse("55555555-5555-5555-5555-555555555555"));
        var vanyaId = new UserId(Guid.Parse("11111111-1111-1111-1111-111111111111"));

        var users = new[]
        {
            User.RegisterWithExternalAuth(
                vanyaId,
                Username.Create("vanya_analyst").Value,
                DisplayName.Create("Ваня").Value,
                ExternalAuthIdentity.Create(AuthProvider.Telegram, "vanya_analyst").Value,
                now.AddDays(-30),
                EmailAddress.Create("vanya@sporim.ru").Value,
                UserRole.User,
                "https://api.dicebear.com/9.x/bottts/svg?seed=vanya").Value,

            User.RegisterWithExternalAuth(
                moderatorId,
                Username.Create("moderator_max").Value,
                DisplayName.Create("Максим (Модератор)").Value,
                ExternalAuthIdentity.Create(AuthProvider.Telegram, "moderator_max").Value,
                now.AddDays(-45),
                EmailAddress.Create("moderator@sporim.ru").Value,
                UserRole.Moderator,
                "https://api.dicebear.com/9.x/bottts/svg?seed=moderator").Value,

            User.RegisterWithExternalAuth(
                adminId,
                Username.Create("admin_root").Value,
                DisplayName.Create("Администратор СПОРИМ").Value,
                ExternalAuthIdentity.Create(AuthProvider.Telegram, "admin_root").Value,
                now.AddDays(-60),
                EmailAddress.Create("admin@sporim.ru").Value,
                UserRole.Admin,
                "https://api.dicebear.com/9.x/bottts/svg?seed=admin").Value
        };

        foreach (var user in users)
        {
            await userRepository.AddAsync(user, cancellationToken);
            await walletRepository.AddAsync(Wallet.CreateWithWelcomeBonus(user.Id, now).Value, cancellationToken);
            await userStatsRepository.AddAsync(UserStats.CreateInitial(user.Id, now).Value, cancellationToken);
        }

        // Open event 1: Esports
        var openEvent1 = PredictionEvent.CreateDraft(
            id: new DomainEventId(Guid.Parse("a1b2c3d4-e5f6-7890-abcd-ef1234567890")),
            slug: EventSlug.Create("team-a-vs-team-b-grand-final").Value,
            creatorId: moderatorId,
            category: EventCategory.Esports,
            title: EventTitle.Create("Победит ли команда А в финале турнира?").Value,
            description: "Финальный матч международного турнира по киберспорту. Команда A vs Команда B. Формат — до 3 побед (Bo5).",
            resolutionRules: "Исход «Да» фиксируется, если Команда А одержит победу в серии (3:0, 3:1 или 3:2) согласно официальному протоколу турнира.",
            schedule: EventSchedule.Create(now.AddDays(5).AddHours(4), now.AddDays(5).AddHours(2)).Value,
            outcomes:
            [
                OutcomeDraft.Create(OutcomeCode.Create("YES").Value, "Да — Команда А победит", 1).Value,
                OutcomeDraft.Create(OutcomeCode.Create("NO").Value, "Нет — Команда А не победит", 2).Value
            ],
            utcNow: now.AddDays(-3)).Value;
        openEvent1.Publish(now.AddDays(-3));

        // Open event 2: Pop culture
        var openEvent2 = PredictionEvent.CreateDraft(
            id: new DomainEventId(Guid.Parse("22222222-e5f6-7890-abcd-ef1234567890")),
            slug: EventSlug.Create("gta-vi-second-trailer-nov-2026").Value,
            creatorId: moderatorId,
            category: EventCategory.PopCulture,
            title: EventTitle.Create("Выйдет ли второй трейлер GTA VI до конца года?").Value,
            description: "Спор о дате публикации второго официального трейлера GTA VI на официальном канале Rockstar Games.",
            resolutionRules: "Исход «Да» фиксируется при появлении официального ролика на YouTube-канале Rockstar Games до указанной даты события.",
            schedule: EventSchedule.Create(now.AddDays(14), now.AddDays(10)).Value,
            outcomes:
            [
                OutcomeDraft.Create(OutcomeCode.Create("YES").Value, "Да — Трейлер выйдет", 1).Value,
                OutcomeDraft.Create(OutcomeCode.Create("NO").Value, "Нет — Релиз перенесут", 2).Value
            ],
            utcNow: now.AddDays(-2)).Value;
        openEvent2.Publish(now.AddDays(-2));

        // Draft event for moderator panel
        var draftEvent = PredictionEvent.CreateDraft(
            id: new DomainEventId(Guid.Parse("66666666-e5f6-7890-abcd-ef1234567890")),
            slug: EventSlug.Create("cs2-major-mvp-draft").Value,
            creatorId: moderatorId,
            category: EventCategory.Esports,
            title: EventTitle.Create("Станет ли снайпер MVP следующего CS2 Major?").Value,
            description: "Черновик события для проверки публикации и редактирования из панели модератора.",
            resolutionRules: "По официальным итогам HLTV MVP award.",
            schedule: EventSchedule.Create(now.AddDays(20), now.AddDays(18)).Value,
            outcomes:
            [
                OutcomeDraft.Create(OutcomeCode.Create("YES").Value, "Да", 1).Value,
                OutcomeDraft.Create(OutcomeCode.Create("NO").Value, "Нет", 2).Value
            ],
            utcNow: now.AddDays(-1)).Value;

        await eventRepository.AddAsync(openEvent1, cancellationToken);
        await eventRepository.AddAsync(openEvent2, cancellationToken);
        await eventRepository.AddAsync(draftEvent, cancellationToken);

        await dbContext.SaveChangesAsync(cancellationToken);
        logger?.LogInformation("DevDatabaseSeeder: seeded initial users and events.");
    }
}
