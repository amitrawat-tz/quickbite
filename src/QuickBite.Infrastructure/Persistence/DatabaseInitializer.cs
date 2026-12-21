using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace QuickBite.Infrastructure.Persistence;

/// <summary>
/// Brings the database up to date when the API starts, so a fresh clone works with no manual steps.
/// Both steps are switched on by configuration and are off by default.
/// </summary>
public sealed class DatabaseInitializer(
    QuickBiteDbContext db,
    SampleDataSeeder seeder,
    IOptions<DatabaseOptions> options)
{
    public async Task InitializeAsync(CancellationToken cancellationToken)
    {
        if (options.Value.ApplyMigrationsOnStartup)
        {
            await db.Database.MigrateAsync(cancellationToken);
        }

        if (options.Value.SeedSampleData)
        {
            await seeder.SeedAsync(cancellationToken);
        }
    }
}

public static class DatabaseInitializerExtensions
{
    public static async Task InitializeDatabaseAsync(this IServiceProvider services, CancellationToken cancellationToken = default)
    {
        await using var scope = services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<DatabaseInitializer>().InitializeAsync(cancellationToken);
    }
}
