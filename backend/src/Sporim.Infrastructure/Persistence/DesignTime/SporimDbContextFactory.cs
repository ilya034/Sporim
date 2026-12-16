using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Sporim.Infrastructure.Persistence.DesignTime;

public sealed class SporimDbContextFactory : IDesignTimeDbContextFactory<SporimDbContext>
{
    private const string DefaultDesignTimeConnectionString =
        "Host=localhost;Port=5432;Database=sporim;Username=postgres;Password=postgres";

    public SporimDbContext CreateDbContext(string[] args)
    {
        var connectionString = Environment.GetEnvironmentVariable("SPORIM_CONNECTION_STRING")
            ?? DefaultDesignTimeConnectionString;

        var optionsBuilder = new DbContextOptionsBuilder<SporimDbContext>();
        optionsBuilder.UseNpgsql(
            connectionString,
            npgsql => npgsql.MigrationsAssembly(typeof(SporimDbContext).Assembly.FullName));

        return new SporimDbContext(optionsBuilder.Options);
    }
}
