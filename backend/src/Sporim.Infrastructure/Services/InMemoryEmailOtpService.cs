using System.Collections.Concurrent;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Logging;
using Sporim.Application.Features.Auth;
using Sporim.Domain.IdentityWallet.ValueObjects;
using Sporim.Domain.Primitives;
using Sporim.Domain.Primitives.Results;
using Sporim.Infrastructure.Options;

namespace Sporim.Infrastructure.Services;

internal sealed class InMemoryEmailOtpService : IEmailOtpService
{
    private sealed record OtpEntry(
        string Code,
        DateTimeOffset ExpiresAtUtc,
        DateTimeOffset CooldownUntilUtc);

    private readonly ConcurrentDictionary<string, OtpEntry> _entries = new(StringComparer.OrdinalIgnoreCase);
    private readonly EmailOtpOptions _options;
    private readonly IDateTimeProvider _dateTimeProvider;
    private readonly ILogger<InMemoryEmailOtpService>? _logger;

    public InMemoryEmailOtpService(
        EmailOtpOptions options,
        IDateTimeProvider dateTimeProvider,
        ILogger<InMemoryEmailOtpService>? logger = null)
    {
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(dateTimeProvider);

        options.Validate();

        _options = options;
        _dateTimeProvider = dateTimeProvider;
        _logger = logger;
    }

    public Task<Result<EmailOtpDispatchResult>> RequestCodeAsync(
        EmailAddress email,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(email);

        var now = _dateTimeProvider.UtcNow;

        if (_options.CooldownSeconds > 0 &&
            _entries.TryGetValue(email.Value, out var existing) &&
            now < existing.CooldownUntilUtc)
        {
            var remainingSeconds = Math.Max(1, (int)Math.Ceiling((existing.CooldownUntilUtc - now).TotalSeconds));
            return Task.FromResult(Result<EmailOtpDispatchResult>.Failure(
                DomainError.Validation(
                    "email",
                    $"Повторный запрос кода возможен через {remainingSeconds} сек.")));
        }

        var code = !string.IsNullOrWhiteSpace(_options.DevFixedCode)
            ? _options.DevFixedCode.Trim()
            : RandomNumberGenerator.GetInt32(100000, 1000000).ToString(CultureInfo.InvariantCulture);

        var entry = new OtpEntry(
            Code: code,
            ExpiresAtUtc: now.AddSeconds(_options.CodeLifetimeSeconds),
            CooldownUntilUtc: now.AddSeconds(_options.CooldownSeconds));

        _entries[email.Value] = entry;
        _logger?.LogInformation("Dev Email OTP code generated for {Email}: {Code}", email.Value, code);

        return Task.FromResult(Result<EmailOtpDispatchResult>.Success(
            new EmailOtpDispatchResult(_options.CooldownSeconds)));
    }

    public Task<Result> VerifyCodeAsync(
        EmailAddress email,
        string code,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(email);

        var trimmedCode = code?.Trim() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(trimmedCode) || string.Equals(trimmedCode, "000000", StringComparison.Ordinal))
        {
            return Task.FromResult(InvalidCodeFailure());
        }

        var now = _dateTimeProvider.UtcNow;
        if (!_entries.TryGetValue(email.Value, out var entry))
        {
            return Task.FromResult(InvalidCodeFailure());
        }

        if (now > entry.ExpiresAtUtc)
        {
            _entries.TryRemove(email.Value, out _);
            return Task.FromResult(InvalidCodeFailure());
        }

        var expectedBytes = Encoding.UTF8.GetBytes(entry.Code);
        var actualBytes = Encoding.UTF8.GetBytes(trimmedCode);
        if (expectedBytes.Length != actualBytes.Length ||
            !CryptographicOperations.FixedTimeEquals(expectedBytes, actualBytes))
        {
            return Task.FromResult(InvalidCodeFailure());
        }

        _entries.TryRemove(email.Value, out _);
        return Task.FromResult(Result.Success());
    }

    private static Result InvalidCodeFailure()
    {
        return Result.Failure(DomainError.Validation(
            "code",
            "Неверный или истёкший одноразовый код."));
    }
}
