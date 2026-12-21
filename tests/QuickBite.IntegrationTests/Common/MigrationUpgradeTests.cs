using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using QuickBite.Domain.Dishes;
using QuickBite.Domain.Orders;
using QuickBite.Infrastructure;
using QuickBite.Infrastructure.Persistence;
using QuickBite.IntegrationTests.Support;

namespace QuickBite.IntegrationTests.Common;

/// <summary>
/// Sprint 1 counts as live, so Sprint 2 must upgrade its database, never recreate it. Each test builds its own
/// database at the last Sprint 1 migration, fills it with Sprint 1 rows using plain SQL (the current model has
/// columns those rows never had), applies the newer migrations and reads the rows back.
/// </summary>
public sealed class MigrationUpgradeTests(ApiFixture fixture) : IAsyncLifetime
{
    private const string LastSprint1Migration = "20261219083014_AddOrders";

    private static readonly Guid RestaurantId = Guid.Parse("0193f5a8-0000-7000-8000-0000000000a1");
    private static readonly Guid PaneerTikkaId = Guid.Parse("0193f5a8-0000-7000-8000-0000000000d1");
    private static readonly Guid RoganJoshId = Guid.Parse("0193f5a8-0000-7000-8000-0000000000d2");
    private static readonly Guid CustomerId = Guid.Parse("0193f5a8-0000-7000-8000-0000000000c1");
    private static readonly Guid CancelledOrderId = Guid.Parse("0193f5a8-0000-7000-8000-0000000000e1");
    private static readonly Guid PlacedOrderId = Guid.Parse("0193f5a8-0000-7000-8000-0000000000e2");
    private static readonly DateTimeOffset Sprint1Time = new(2026, 12, 1, 10, 0, 0, TimeSpan.Zero);

    private readonly string _database = $"upgrade_{Guid.NewGuid():N}";
    private ServiceProvider _services = null!;

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync()
    {
        await ExecuteOnServerAsync($"CREATE DATABASE {_database}");

        var connectionString = new NpgsqlConnectionStringBuilder(fixture.ConnectionString) { Database = _database }.ConnectionString;
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["ConnectionStrings:QuickBite"] = connectionString })
            .Build();

        // The same registration the API uses, so the model and naming match production.
        _services = new ServiceCollection().AddLogging().AddInfrastructure(configuration).BuildServiceProvider();
    }

    public async ValueTask DisposeAsync()
    {
        await _services.DisposeAsync();
        await ExecuteOnServerAsync($"DROP DATABASE IF EXISTS {_database} WITH (FORCE)");
    }

    [Fact]
    public async Task Upgrade_KeepsSprint1Dishes_AsNotVegetarian()
    {
        await UpgradeFromSprint1Async();

        await using var db = CreateDbContext();
        var dishes = await db.Dishes.AsNoTracking().OrderBy(d => d.Name).ToListAsync(Ct);

        dishes.Select(d => (d.Id, d.RestaurantId, d.Name, d.Description, d.Price.Amount, d.Category, d.IsAvailable, d.IsVegetarian))
            .ShouldBe(
            [
                (PaneerTikkaId, RestaurantId, "Paneer Tikka", "Cottage cheese from the tandoor", 160.00m, DishCategory.Starter, true, false),
                (RoganJoshId, RestaurantId, "Rogan Josh", null, 380.00m, DishCategory.MainCourse, false, false),
            ]);
    }

    // Sprint 1 cancelled orders without asking why. They stay cancelled, with no reason and no time.
    [Fact]
    public async Task Upgrade_KeepsSprint1CancelledOrders_WithoutReasonOrTime()
    {
        await UpgradeFromSprint1Async();

        await using var db = CreateDbContext();
        var orders = await db.Orders.AsNoTracking().OrderBy(o => o.Id).ToListAsync(Ct);

        orders.Select(o => (o.Id, o.Status, o.StatusChangedAt, o.Total.Amount, o.Lines.Count, o.CancellationReason, o.CancelledAt))
            .ShouldBe(
            [
                (CancelledOrderId, OrderStatus.Cancelled, Sprint1Time.AddMinutes(5), 200.00m, 1, (string?)null, (DateTimeOffset?)null),
                (PlacedOrderId, OrderStatus.Placed, Sprint1Time, 420.00m, 1, null, null),
            ]);
    }

    // The check constraint added with the columns accepts a cancellation made after the upgrade.
    [Fact]
    public async Task Upgrade_Sprint1PlacedOrder_CanBeCancelledWithAReason()
    {
        await UpgradeFromSprint1Async();
        var cancelledAt = Sprint1Time.AddDays(20);

        await using (var db = CreateDbContext())
        {
            var order = await db.Orders.SingleAsync(o => o.Id == PlacedOrderId, Ct);
            order.Cancel("Ordered by mistake", cancelledAt);
            await db.SaveChangesAsync(Ct);
        }

        await using var check = CreateDbContext();
        var cancelled = await check.Orders.AsNoTracking().SingleAsync(o => o.Id == PlacedOrderId, Ct);
        (cancelled.Status, cancelled.CancellationReason, cancelled.CancelledAt).ShouldBe((OrderStatus.Cancelled, "Ordered by mistake", cancelledAt));
    }

    private async Task UpgradeFromSprint1Async()
    {
        await using var db = CreateDbContext();

        await db.GetService<IMigrator>().MigrateAsync(LastSprint1Migration, Ct);
        await InsertSprint1DataAsync(db);
        await db.Database.MigrateAsync(Ct);

        (await db.Database.GetPendingMigrationsAsync(Ct)).ShouldBeEmpty();
    }

    // Only the columns that existed when Sprint 1 shipped.
    private static async Task InsertSprint1DataAsync(QuickBiteDbContext db)
    {
        var cancelledAt = Sprint1Time.AddMinutes(5);

        await db.Database.ExecuteSqlAsync(
            $"INSERT INTO restaurants (id, name, city, is_open, joined_at) VALUES ({RestaurantId}, 'Saffron Table', 'Bengaluru', TRUE, {Sprint1Time})",
            Ct);
        await db.Database.ExecuteSqlAsync(
            $"""
            INSERT INTO dishes (id, restaurant_id, name, description, price, category, is_available) VALUES
                ({PaneerTikkaId}, {RestaurantId}, 'Paneer Tikka', 'Cottage cheese from the tandoor', 160.00, 'Starter', TRUE),
                ({RoganJoshId}, {RestaurantId}, 'Rogan Josh', NULL, 380.00, 'MainCourse', FALSE)
            """,
            Ct);
        await db.Database.ExecuteSqlAsync(
            $"INSERT INTO customers (id, full_name, email, phone, joined_at) VALUES ({CustomerId}, 'Priya Sharma', 'priya@example.com', '9876543210', {Sprint1Time})",
            Ct);
        await db.Database.ExecuteSqlAsync(
            $"""
            INSERT INTO orders (id, customer_id, restaurant_id, status, placed_at, status_changed_at, subtotal, delivery_fee, total) VALUES
                ({CancelledOrderId}, {CustomerId}, {RestaurantId}, 'Cancelled', {Sprint1Time}, {cancelledAt}, 160.00, 40.00, 200.00),
                ({PlacedOrderId}, {CustomerId}, {RestaurantId}, 'Placed', {Sprint1Time}, {Sprint1Time}, 380.00, 40.00, 420.00)
            """,
            Ct);
        await db.Database.ExecuteSqlAsync(
            $"""
            INSERT INTO order_lines (order_id, dish_id, dish_name, unit_price, quantity, line_total) VALUES
                ({CancelledOrderId}, {PaneerTikkaId}, 'Paneer Tikka', 160.00, 1, 160.00),
                ({PlacedOrderId}, {RoganJoshId}, 'Rogan Josh', 380.00, 1, 380.00)
            """,
            Ct);
    }

    private QuickBiteDbContext CreateDbContext() =>
        _services.CreateScope().ServiceProvider.GetRequiredService<QuickBiteDbContext>();

    private async Task ExecuteOnServerAsync(string sql)
    {
        await using var connection = new NpgsqlConnection(fixture.ConnectionString);
        await connection.OpenAsync(Ct);
        await using var command = new NpgsqlCommand(sql, connection);
        await command.ExecuteNonQueryAsync(Ct);
    }
}
