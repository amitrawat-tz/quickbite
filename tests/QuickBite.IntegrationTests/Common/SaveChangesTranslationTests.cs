using Microsoft.EntityFrameworkCore;
using QuickBite.Application.Common.Exceptions;
using QuickBite.Domain.Customers;
using QuickBite.Domain.Dishes;
using QuickBite.Domain.Restaurants;
using QuickBite.IntegrationTests.Support;

namespace QuickBite.IntegrationTests.Common;

/// <summary>
/// The database is the last line of defence. These tests skip the handlers' checks and write straight
/// through the DbContext, to show which constraint errors become domain exceptions and which do not.
/// </summary>
public class SaveChangesTranslationTests(ApiFixture fixture) : IntegrationTest(fixture)
{
    private static readonly DateTimeOffset Now = QuickBiteApiFactory.StartTime;

    [Fact]
    public async Task DuplicateEmailRace_BecomesDuplicateEmailException()
    {
        // Two sign-ups that both passed the "email exists?" check before either saved.
        await using var first = Fixture.CreateDbContext();
        await using var second = Fixture.CreateDbContext();
        first.Customers.Add(Customer.SignUp("Priya Sharma", Email.Create("priya@example.com"), PhoneNumber.Create("9876543210"), Now));
        second.Customers.Add(Customer.SignUp("Priya S", Email.Create("PRIYA@example.com"), PhoneNumber.Create("9123456780"), Now));
        await first.SaveChangesAsync(Ct);

        var ex = await Should.ThrowAsync<DuplicateEmailException>(() => second.SaveChangesAsync(Ct));

        ex.InnerException.ShouldBeOfType<DbUpdateException>();
    }

    [Fact]
    public async Task OtherUniqueViolation_IsNotTranslated()
    {
        var restaurant = Restaurant.Create("Saffron Table", "Bengaluru", Now);
        await using (var first = Fixture.CreateDbContext())
        {
            first.Restaurants.Add(restaurant);
            await first.SaveChangesAsync(Ct);
        }

        await using var second = Fixture.CreateDbContext();
        second.Restaurants.Add(restaurant);

        await Should.ThrowAsync<DbUpdateException>(() => second.SaveChangesAsync(Ct));
    }

    [Fact]
    public async Task ForeignKeyViolation_IsNotTranslated()
    {
        await using var db = Fixture.CreateDbContext();
        db.Dishes.Add(Dish.Create(Guid.NewGuid(), "Orphan", null, 10m, DishCategory.Starter, isVegetarian: false));

        await Should.ThrowAsync<DbUpdateException>(() => db.SaveChangesAsync(Ct));
    }

    [Fact]
    public async Task UpdateOfADeletedRow_BecomesConcurrencyConflict()
    {
        var restaurant = Restaurant.Create("Saffron Table", "Bengaluru", Now);
        await using var db = Fixture.CreateDbContext();
        db.Restaurants.Add(restaurant);
        await db.SaveChangesAsync(Ct);
        await db.Restaurants.Where(r => r.Id == restaurant.Id).ExecuteDeleteAsync(Ct);

        restaurant.Open();

        var ex = await Should.ThrowAsync<ConcurrencyConflictException>(() => db.SaveChangesAsync(Ct));

        ex.InnerException.ShouldBeOfType<DbUpdateConcurrencyException>();
    }
}
