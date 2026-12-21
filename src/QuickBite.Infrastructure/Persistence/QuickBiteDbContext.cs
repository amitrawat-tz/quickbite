using Microsoft.EntityFrameworkCore;
using Npgsql;
using QuickBite.Application.Common.Exceptions;
using QuickBite.Application.Common.Persistence;
using QuickBite.Domain.Customers;
using QuickBite.Domain.Dishes;
using QuickBite.Domain.Orders;
using QuickBite.Domain.Restaurants;
using QuickBite.Infrastructure.Customers;

namespace QuickBite.Infrastructure.Persistence;

public sealed class QuickBiteDbContext(DbContextOptions<QuickBiteDbContext> options)
    : DbContext(options), IUnitOfWork
{
    public DbSet<Restaurant> Restaurants => Set<Restaurant>();

    public DbSet<Dish> Dishes => Set<Dish>();

    public DbSet<Customer> Customers => Set<Customer>();

    public DbSet<Order> Orders => Set<Order>();

    /// <summary>
    /// Turns database errors that have a business meaning into the domain exceptions the API already maps,
    /// so a race caught by a constraint gives the client the same response as the normal check.
    /// </summary>
    public override async Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
    {
        try
        {
            return await base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
        }
        catch (DbUpdateException ex) when (IsUniqueViolation(ex, CustomerConfiguration.EmailIndexName))
        {
            throw new DuplicateEmailException(ex);
        }
        catch (DbUpdateConcurrencyException ex)
        {
            throw new ConcurrencyConflictException(ex);
        }
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder) =>
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(QuickBiteDbContext).Assembly);

    private static bool IsUniqueViolation(DbUpdateException exception, string constraintName) =>
        exception.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation } postgres
        && postgres.ConstraintName == constraintName;
}
