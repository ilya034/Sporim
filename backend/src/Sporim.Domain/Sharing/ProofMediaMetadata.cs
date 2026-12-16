using Sporim.Domain.Primitives;
using Sporim.Domain.Primitives.Ids;
using Sporim.Domain.Primitives.Results;
using ShortCode = Sporim.Domain.Predictions.ValueObjects.ShortCode;

namespace Sporim.Domain.Sharing;

/// <summary>
///     Состояние рендеринга OpenGraph-карточки прогноза.
///     Вынесено из таблицы predictions, чтобы перерендеринг после резолюции не нарушал неизменяемость прогноза.
/// </summary>
public sealed class ProofMediaMetadata : AggregateRoot<PredictionId>
{
    private ProofMediaMetadata(
        PredictionId predictionId,
        ShortCode shortCode,
        Uri? ogImageUrl,
        int renderVersion,
        MediaRenderStatus status,
        string? failureReason,
        DateTimeOffset? renderedAtUtc)
        : base(predictionId)
    {
        ShortCode = shortCode;
        OgImageUrl = ogImageUrl;
        RenderVersion = renderVersion;
        Status = status;
        FailureReason = failureReason;
        RenderedAtUtc = renderedAtUtc;
    }

    public PredictionId PredictionId => Id;
    public ShortCode ShortCode { get; }
    public Uri? OgImageUrl { get; private set; }
    public int RenderVersion { get; private set; }
    public MediaRenderStatus Status { get; private set; }
    public string? FailureReason { get; private set; }
    public DateTimeOffset? RenderedAtUtc { get; private set; }

    public ProofLink Link => ProofLink.For(ShortCode);

    public static Result<ProofMediaMetadata> CreatePending(PredictionId predictionId, ShortCode shortCode)
    {
        if (predictionId.IsEmpty)
        {
            return Result<ProofMediaMetadata>.Failure(DomainError.Validation("predictionId",
                "Идентификатор прогноза не может быть пустым."));
        }

        ArgumentNullException.ThrowIfNull(shortCode);

        return Result<ProofMediaMetadata>.Success(new ProofMediaMetadata(
            predictionId,
            shortCode,
            null,
            1,
            MediaRenderStatus.Pending,
            null,
            null));
    }

    public static ProofMediaMetadata Rehydrate(
        PredictionId predictionId,
        ShortCode shortCode,
        Uri? ogImageUrl,
        int renderVersion,
        MediaRenderStatus status,
        string? failureReason,
        DateTimeOffset? renderedAtUtc)
    {
        if (predictionId.IsEmpty)
        {
            throw new ArgumentException("Идентификатор прогноза не может быть пустым.", nameof(predictionId));
        }

        ArgumentNullException.ThrowIfNull(shortCode);

        if (renderVersion < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(renderVersion), "Версия рендера должна быть не меньше 1.");
        }

        if (!Enum.IsDefined(status))
        {
            throw new ArgumentOutOfRangeException(nameof(status), "Указан неизвестный статус рендера медиа.");
        }

        return new ProofMediaMetadata(
            predictionId,
            shortCode,
            ogImageUrl,
            renderVersion,
            status,
            failureReason,
            renderedAtUtc?.ToUniversalTime());
    }

    public Result MarkReady(Uri ogImageUrl, DateTimeOffset utcNow)
    {
        ArgumentNullException.ThrowIfNull(ogImageUrl);

        if (!ogImageUrl.IsAbsoluteUri ||
            (ogImageUrl.Scheme != Uri.UriSchemeHttp && ogImageUrl.Scheme != Uri.UriSchemeHttps))
        {
            return Result.Failure(DomainError.Validation(
                "ogImageUrl",
                "Ссылка на OpenGraph-изображение должна быть абсолютным HTTP/HTTPS URL."));
        }

        if (Status == MediaRenderStatus.Ready && OgImageUrl == ogImageUrl)
        {
            return Result.Success();
        }

        OgImageUrl = ogImageUrl;
        Status = MediaRenderStatus.Ready;
        FailureReason = null;
        RenderedAtUtc = utcNow.ToUniversalTime();
        return Result.Success();
    }

    public Result MarkFailed(string failureReason)
    {
        if (string.IsNullOrWhiteSpace(failureReason))
        {
            return Result.Failure(DomainError.Validation("failureReason", "Причина ошибки рендеринга обязательна."));
        }

        Status = MediaRenderStatus.Failed;
        FailureReason = failureReason.Trim();
        return Result.Success();
    }

    public void ScheduleRerender()
    {
        if (Status == MediaRenderStatus.Pending)
        {
            return;
        }

        RenderVersion = checked(RenderVersion + 1);
        Status = MediaRenderStatus.Pending;
        FailureReason = null;
    }
}
