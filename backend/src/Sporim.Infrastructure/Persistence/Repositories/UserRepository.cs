using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using Sporim.Domain.IdentityWallet;
using Sporim.Domain.IdentityWallet.Repositories;
using Sporim.Domain.IdentityWallet.ValueObjects;
using Sporim.Domain.Primitives.Ids;
using Sporim.Infrastructure.Persistence.Entities;
using Sporim.Infrastructure.Persistence.Mappers;

namespace Sporim.Infrastructure.Persistence.Repositories;

internal sealed class UserRepository(SporimDbContext dbContext) : IUserRepository
{
    public async Task<User?> GetByIdAsync(UserId id, CancellationToken cancellationToken = default)
    {
        if (dbContext.Tracker.Users.TryGet(id, out var cached))
        {
            return cached;
        }

        var entity = await dbContext.Users
            .FirstOrDefaultAsync(u => u.Id == id.Value, cancellationToken);

        return MapAndTrack(entity);
    }

    public Task<User?> GetByUsernameAsync(Username username, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(username);
        return FindByAlternateKeyAsync(
            u => u.Username == username,
            u => u.Username == username.Value,
            cancellationToken);
    }

    public Task<User?> GetByEmailAsync(EmailAddress email, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(email);
        return FindByAlternateKeyAsync(
            u => u.Email == email,
            u => u.Email == email.Value,
            cancellationToken);
    }

    public Task<User?> GetByExternalAuthAsync(
        ExternalAuthIdentity externalAuth,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(externalAuth);
        return FindByAlternateKeyAsync(
            u => u.ExternalAuth == externalAuth,
            u => u.AuthProvider == externalAuth.Provider && u.ExternalAuthId == externalAuth.ExternalId,
            cancellationToken);
    }

    public async Task AddAsync(User user, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(user);

        var entity = UserMapper.ToEntity(user);
        await dbContext.Users.AddAsync(entity, cancellationToken);
        dbContext.Tracker.TrackUser(user, entity);
    }

    private async Task<User?> FindByAlternateKeyAsync(
        Func<User, bool> trackedPredicate,
        Expression<Func<UserEntity, bool>> dbPredicate,
        CancellationToken cancellationToken)
    {
        if (dbContext.Tracker.Users.TryFind(trackedPredicate, out var cached))
        {
            return cached;
        }

        var entity = await dbContext.Users
            .FirstOrDefaultAsync(dbPredicate, cancellationToken);

        return MapAndTrack(entity, trackedPredicate);
    }

    private User? MapAndTrack(UserEntity? entity, Func<User, bool>? expectedPredicate = null)
    {
        if (entity is null)
        {
            return null;
        }

        var userId = new UserId(entity.Id);
        if (dbContext.Tracker.Users.TryGet(userId, out var cached))
        {
            return expectedPredicate is null || expectedPredicate(cached) ? cached : null;
        }

        var user = UserMapper.ToDomain(entity);
        return dbContext.Tracker.TrackUser(user, entity);
    }
}
