using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using QuickBite.Infrastructure.Persistence;
using QuickBite.IntegrationTests.Support;
using Respawn;
using Testcontainers.PostgreSql;

[assembly: AssemblyFixture(typeof(ApiFixture))]

namespace QuickBite.IntegrationTests.Support;

/// <summary>
/// One PostgreSQL container and one API host for the whole test run. Tests share them and start
/// from an empty database because <see cref="ResetDatabaseAsync"/> runs before each test.
/// </summary>
public sealed class ApiFixture : IAsyncLifetime
{
    private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder("postgres:17-alpine").Build();
    private Respawner? _respawner;

    public QuickBiteApiFactory Factory { get; private set; } = null!;

    public string ConnectionString => _postgres.GetConnectionString();

    public async ValueTask InitializeAsync()
    {
        await _postgres.StartAsync();
        Factory = new QuickBiteApiFactory(ConnectionString);

        // Creating the client starts the host, which applies the migrations.
        Factory.CreateClient().Dispose();
    }

    public async Task ResetDatabaseAsync()
    {
        await using var connection = new NpgsqlConnection(ConnectionString);
        await connection.OpenAsync();

        _respawner ??= await Respawner.CreateAsync(connection, new RespawnerOptions
        {
            DbAdapter = DbAdapter.Postgres,
            SchemasToInclude = ["public"],
            TablesToIgnore = ["__EFMigrationsHistory"],
        });

        await _respawner.ResetAsync(connection);
        Factory.Clock.Set(QuickBiteApiFactory.StartTime);
        Factory.SqlCommands.Reset();
    }

    public QuickBiteDbContext CreateDbContext() =>
        Factory.Services.CreateScope().ServiceProvider.GetRequiredService<QuickBiteDbContext>();

    public async ValueTask DisposeAsync()
    {
        await Factory.DisposeAsync();
        await _postgres.DisposeAsync();
    }
}
