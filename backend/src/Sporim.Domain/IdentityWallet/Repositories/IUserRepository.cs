using Sporim.Domain.IdentityWallet.ValueObjects;
using Sporim.Domain.Primitives.Ids;

namespace Sporim.Domain.IdentityWallet.Repositories;

public interface IUserRepository
{
    Task<User?> GetByIdAsync(UserId id, CancellationToken cancellationToken = default);
    Task<User?> GetByUsernameAsync(Username username, CancellationToken cancellationToken = default);
    Task<User?> GetByEmailAsync(EmailAddress email, CancellationToken cancellationToken = default);

    Task<User?> GetByExternalAuthAsync(ExternalAuthIdentity externalAuth,
        CancellationToken cancellationToken = default);

    Task AddAsync(User user, CancellationToken cancellationToken = default);
}
