using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Sporim.Infrastructure.Persistence;
using Testcontainers.PostgreSql;
using Xunit;

namespace Sporim.Api.Tests.Integration;

public sealed class PostgresApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    public const string TestJwtSigningKey = "sporim-integration-test-jwt-signing-key-at-least-32-bytes";
    public const string TestFixedOtpCode = "482910";

    private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder("postgres:16-alpine")
        .WithDatabase("sporim_test")
        .WithUsername("sporim")
        .WithPassword("sporim_test_password")
        .Build();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");
        builder.UseSetting("ConnectionStrings:DefaultConnection", _postgres.GetConnectionString());
        builder.UseSetting("Jwt:Issuer", "sporim.api");
        builder.UseSetting("Jwt:Audience", "sporim.client");
        builder.UseSetting("Jwt:SigningKey", TestJwtSigningKey);
        builder.UseSetting("Jwt:AccessTokenLifetimeMinutes", "120");
        builder.UseSetting("EmailOtp:CooldownSeconds", "60");
        builder.UseSetting("EmailOtp:CodeLifetimeSeconds", "600");
        builder.UseSetting("EmailOtp:DevFixedCode", TestFixedOtpCode);
        builder.UseSetting("Database:ApplyMigrationsOnStartup", "false");
        builder.UseSetting("BackgroundJobs:Enabled", "false");
        builder.UseSetting("RateLimiting:Enabled", "false");
        builder.UseSetting("Seeding:Enabled", "false");
    }

    public async Task InitializeAsync()
    {
        await _postgres.StartAsync();

        using var scope = Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<SporimDbContext>();
        await dbContext.Database.MigrateAsync();
    }

    public new async Task DisposeAsync()
    {
        await base.DisposeAsync();
        await _postgres.DisposeAsync();
    }
}
