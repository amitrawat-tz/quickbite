using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using QuickBite.Infrastructure.Persistence;

namespace QuickBite.IntegrationTests.Support;

public sealed class QuickBiteApiFactory(string connectionString) : WebApplicationFactory<Program>
{
    public static readonly DateTimeOffset StartTime = new(2026, 12, 20, 9, 30, 0, TimeSpan.Zero);

    public TestClock Clock { get; } = new(StartTime);

    public SqlCommandCounter SqlCommands { get; } = new();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("ConnectionStrings:QuickBite", connectionString);
        builder.UseSetting("Database:ApplyMigrationsOnStartup", "true");
        builder.UseSetting("Database:SeedSampleData", "false");
        builder.UseSetting("OpenApi:Enabled", "true");

        builder.ConfigureTestServices(services =>
        {
            services.AddSingleton<TimeProvider>(Clock);
            services.ConfigureDbContext<QuickBiteDbContext>(options => options.AddInterceptors(SqlCommands));
        });
    }
}
