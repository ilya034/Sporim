using Sporim.Domain.IdentityWallet.ValueObjects;
using Sporim.Domain.Primitives.Results;

namespace Sporim.Infrastructure.Services;

internal interface IEmailOtpSender
{
    bool IsExternalDeliveryEnabled { get; }

    Task<Result> SendOtpAsync(
        EmailAddress recipient,
        string code,
        TimeSpan lifetime,
        CancellationToken cancellationToken = default);
}

internal sealed class NoOpEmailOtpSender : IEmailOtpSender
{
    public static readonly NoOpEmailOtpSender Instance = new();

    public bool IsExternalDeliveryEnabled => false;

    public Task<Result> SendOtpAsync(
        EmailAddress recipient,
        string code,
        TimeSpan lifetime,
        CancellationToken cancellationToken = default)
    {
        return Task.FromResult(Result.Success());
    }
}
