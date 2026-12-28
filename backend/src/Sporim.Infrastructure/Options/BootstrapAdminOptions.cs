namespace Sporim.Infrastructure.Options;

public sealed class BootstrapAdminOptions
{
    public const string SectionName = "BootstrapAdmin";

    public bool Enabled { get; init; }
    public string? Email { get; init; }
    public string? Username { get; init; }
    public string? DisplayName { get; init; }
}
