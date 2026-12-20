using FluentValidation;
using Sporim.Application.Abstractions.Data;
using Sporim.Application.Abstractions.Messaging;
using Sporim.Application.Abstractions.Security;
using Sporim.Application.Common.Validation;
using Sporim.Application.Features.Events.Queries;
using Sporim.Domain.Events.Repositories;
using Sporim.Domain.Events.ValueObjects;
using Sporim.Domain.IdentityWallet.Repositories;
using Sporim.Domain.Primitives;
using Sporim.Domain.Primitives.Ids;
using Sporim.Domain.Primitives.Results;
using Sporim.Domain.Resolution.Repositories;
using Sporim.Domain.Resolution.Services;

namespace Sporim.Application.Features.Moderation.Commands.CreateDraftEvent;

public sealed class CreateDraftEventCommandHandler(
    IValidator<CreateDraftEventCommand> validator,
    ICurrentUserContext currentUserContext,
    IUserRepository userRepository,
    IEventRepository eventRepository,
    IEventReadRepository eventReadRepository,
    IAuditLogRepository auditLogRepository,
    EventModerationService moderationService,
    IUnitOfWork unitOfWork,
    IDateTimeProvider dateTimeProvider)
    : ICommandHandler<CreateDraftEventCommand, EventDetailsReadModel>
{
    public async Task<Result<EventDetailsReadModel>> HandleAsync(
        CreateDraftEventCommand command,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);

        var actorResult = await ModerationHelper.RequireModeratorAsync(
            currentUserContext,
            userRepository,
            cancellationToken);

        if (actorResult.IsFailure)
        {
            return Result<EventDetailsReadModel>.Failure(actorResult.Error!);
        }

        var validation = await validator.ValidateAsync(command, cancellationToken);
        if (!validation.IsValid)
        {
            return validation.ToFailureResult<EventDetailsReadModel>();
        }

        var titleResult = EventTitle.Create(command.Title);
        if (titleResult.IsFailure)
        {
            return Result<EventDetailsReadModel>.Failure(titleResult.Error!);
        }

        var slugResult = await ResolveUniqueSlugAsync(command.Slug, titleResult.Value.Value, cancellationToken);
        if (slugResult.IsFailure)
        {
            return Result<EventDetailsReadModel>.Failure(slugResult.Error!);
        }

        var scheduleResult = EventSchedule.Create(command.EventDate, command.AcceptUntil);
        if (scheduleResult.IsFailure)
        {
            return Result<EventDetailsReadModel>.Failure(scheduleResult.Error!);
        }

        var outcomesResult = ModerationHelper.BuildOutcomeDrafts(command.Outcomes);
        if (outcomesResult.IsFailure)
        {
            return Result<EventDetailsReadModel>.Failure(outcomesResult.Error!);
        }

        var now = dateTimeProvider.UtcNow;
        var eventId = EventId.New();

        var draftResult = moderationService.CreateDraft(
            actor: actorResult.Value,
            eventId: eventId,
            slug: slugResult.Value,
            category: command.Category,
            title: titleResult.Value,
            description: command.Description,
            resolutionRules: command.ResolutionRules,
            schedule: scheduleResult.Value,
            outcomes: outcomesResult.Value,
            utcNow: now);

        if (draftResult.IsFailure)
        {
            return Result<EventDetailsReadModel>.Failure(draftResult.Error!);
        }

        var (predictionEvent, auditLog) = draftResult.Value;

        await unitOfWork.ExecuteInTransactionAsync(async ct =>
        {
            await eventRepository.AddAsync(predictionEvent, ct);
            await auditLogRepository.AddAsync(auditLog, ct);
            await unitOfWork.SaveChangesAsync(ct);
        }, cancellationToken);

        var details = await eventReadRepository.GetDetailsByIdAsync(
            predictionEvent.Id,
            actorResult.Value.Id,
            dateTimeProvider.UtcNow,
            cancellationToken);

        return details is null
            ? Result<EventDetailsReadModel>.Failure(DomainError.Internal("Не удалось загрузить созданный черновик события."))
            : Result<EventDetailsReadModel>.Success(details);
    }

    private async Task<Result<EventSlug>> ResolveUniqueSlugAsync(
        string? explicitSlug,
        string title,
        CancellationToken cancellationToken)
    {
        if (!string.IsNullOrWhiteSpace(explicitSlug))
        {
            var created = EventSlug.Create(explicitSlug);
            if (created.IsFailure)
            {
                return created;
            }

            var existing = await eventRepository.GetBySlugAsync(created.Value, cancellationToken);
            if (existing is not null)
            {
                return Result<EventSlug>.Failure(DomainError.Validation(
                    "slug",
                    "Событие с таким slug уже существует."));
            }

            return created;
        }

        var generated = EventSlug.FromTitle(title);
        if (generated.IsFailure)
        {
            generated = EventSlug.Create($"event-{Guid.NewGuid():N}"[..16]);
        }

        var baseSlug = generated.Value.Value;
        if (await eventRepository.GetBySlugAsync(generated.Value, cancellationToken) is null)
        {
            return generated;
        }

        for (var i = 2; i <= 20; i++)
        {
            var suffix = $"-{i}";
            var maxPrefix = EventSlug.MaxLength - suffix.Length;
            var prefix = baseSlug.Length > maxPrefix ? baseSlug[..maxPrefix].TrimEnd('-') : baseSlug;
            var candidate = EventSlug.Create($"{prefix}{suffix}");
            if (candidate.IsSuccess && await eventRepository.GetBySlugAsync(candidate.Value, cancellationToken) is null)
            {
                return candidate;
            }
        }

        var randomSuffix = $"-{Guid.NewGuid():N}"[..9];
        var fallbackMax = EventSlug.MaxLength - randomSuffix.Length;
        var fallbackPrefix = baseSlug.Length > fallbackMax ? baseSlug[..fallbackMax].TrimEnd('-') : baseSlug;
        return EventSlug.Create($"{fallbackPrefix}{randomSuffix}");
    }
}
