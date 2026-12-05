namespace Sporim.Domain.Resolution.Services;

public sealed record EventResolutionOutcome(EventResolution Resolution, AuditLog AuditLog);
