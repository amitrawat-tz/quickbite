using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using QuickBite.Application.Orders;
using QuickBite.Domain.Customers;
using QuickBite.Domain.Dishes;
using QuickBite.Domain.Orders;
using QuickBite.Domain.Restaurants;
using static QuickBite.Domain.Dishes.DishCategory;

namespace QuickBite.Infrastructure.Persistence;

/// <summary>
/// Loads sample data into an empty database so there is something to browse straight after a fresh clone.
/// Everything is created through the domain factories, so it obeys the same rules as real requests.
/// </summary>
public sealed class SampleDataSeeder(QuickBiteDbContext db, TimeProvider clock, IOptions<DeliveryFeeOptions> deliveryFees)
{
    private const bool Veg = true;
    private const bool NonVeg = false;

    // Saffron Table's prices make the brief's delivery fee examples one order each:
    // 2 x Paneer Tikka = 320.00, Veg Biryani + Butter Chicken = 499.99, 2 x Butter Chicken = 500.00.
    private static readonly SampleRestaurant[] SampleRestaurants =
    [
        new("Saffron Table", "Bengaluru", IsOpen: true, JoinedDaysAgo: 60,
        [
            new("Paneer Tikka", "Cottage cheese cubes grilled in the tandoor", 160.00m, Starter, Veg),
            new("Veg Biryani", "Basmati rice layered with seasonal vegetables", 249.99m, MainCourse, Veg),
            new("Butter Chicken", "Chicken in a mild tomato and butter gravy", 250.00m, MainCourse, NonVeg),
            new("Gulab Jamun", "Two milk dumplings in rose syrup", 90.00m, Dessert, Veg),
            new("Masala Chai", null, 40.00m, Beverage, Veg),
            new("Rogan Josh", "Kashmiri lamb curry", 380.00m, MainCourse, NonVeg, IsAvailable: false),
        ]),
        new("Idli & Co", "Bengaluru", IsOpen: true, JoinedDaysAgo: 45,
        [
            new("Medu Vada", "Crisp lentil doughnuts with chutney", 70.00m, Starter, Veg),
            new("Masala Dosa", "Rice crepe with spiced potato filling", 120.00m, MainCourse, Veg),
            new("Idli Sambar", "Four steamed rice cakes with sambar", 80.00m, MainCourse, Veg),
            new("Kesari Bath", null, 60.00m, Dessert, Veg),
            new("Filter Coffee", null, 35.00m, Beverage, Veg),
            new("Ven Pongal", "Rice and lentils with pepper and ghee", 110.00m, MainCourse, Veg, IsAvailable: false),
        ]),
        new("Konkan Kitchen", "Mumbai", IsOpen: true, JoinedDaysAgo: 30,
        [
            new("Prawn Rava Fry", "Semolina-crusted prawns", 320.00m, Starter, NonVeg),
            new("Fish Thali", "Fish curry, fried fish, rice and sol kadhi", 450.00m, MainCourse, NonVeg),
            new("Chicken Sukka", "Dry chicken with roasted coconut", 340.00m, MainCourse, NonVeg),
            new("Ukadiche Modak", "Steamed rice dumplings with coconut and jaggery", 120.00m, Dessert, Veg),
            new("Sol Kadhi", "Kokum and coconut milk cooler", 60.00m, Beverage, Veg),
            new("Crab Masala", null, 520.00m, MainCourse, NonVeg, IsAvailable: false),
        ]),
        new("Vada Pav Street", "Mumbai", IsOpen: false, JoinedDaysAgo: 20,
        [
            new("Vada Pav", "Spiced potato fritter in a bun", 25.00m, MainCourse, Veg),
            new("Misal Pav", "Sprouted lentil curry with bread", 90.00m, MainCourse, Veg),
            new("Kanda Bhaji", "Onion fritters", 50.00m, Starter, Veg),
            new("Sheera", null, 40.00m, Dessert, Veg),
            new("Cutting Chai", null, 15.00m, Beverage, Veg, IsAvailable: false),
        ]),
        new("Tandoor Trail", "Delhi", IsOpen: true, JoinedDaysAgo: 10,
        [
            new("Chicken Tikka", "Boneless chicken from the tandoor", 280.00m, Starter, NonVeg),
            new("Dal Makhani", "Black lentils slow-cooked overnight", 220.00m, MainCourse, Veg),
            new("Butter Naan", null, 50.00m, MainCourse, Veg),
            new("Phirni", "Ground rice pudding with cardamom", 100.00m, Dessert, Veg),
            new("Sweet Lassi", null, 80.00m, Beverage, Veg),
            new("Seekh Kebab", "Minced lamb skewers", 300.00m, Starter, NonVeg, IsAvailable: false),
        ]),
        new("Chaat Corner", "Delhi", IsOpen: false, JoinedDaysAgo: 5,
        [
            new("Aloo Tikki", "Potato patties with chutneys", 60.00m, Starter, Veg),
            new("Chole Bhature", "Chickpea curry with fried bread", 140.00m, MainCourse, Veg),
            new("Rabri", null, 90.00m, Dessert, Veg),
            new("Masala Shikanji", "Spiced lemonade", 50.00m, Beverage, Veg),
            new("Dahi Bhalla", "Lentil dumplings in yoghurt", 80.00m, Starter, Veg, IsAvailable: false),
        ]),
    ];

    private static readonly (string FullName, string Email, string Phone)[] SampleCustomers =
    [
        ("Priya Sharma", "priya.sharma@example.com", "9876543210"),
        ("Rahul Verma", "rahul.verma@example.com", "9876543211"),
        ("Ananya Iyer", "ananya.iyer@example.com", "9876543212"),
    ];

    // One order in each of four statuses, so order history (US-12) and a restaurant's incoming orders have
    // something to show straight away. They are placed, moved on and cancelled through the domain, with the
    // configured delivery fee, exactly as the API would do it.
    private static readonly SampleOrder[] SampleOrders =
    [
        new("Rahul Verma", "Tandoor Trail", PlacedMinutesAgo: 2 * 24 * 60, [new("Dal Makhani", 1), new("Butter Naan", 2)],
            ReachedStatus: OrderStatus.Delivered),
        new("Ananya Iyer", "Idli & Co", PlacedMinutesAgo: 24 * 60, [new("Masala Dosa", 2), new("Filter Coffee", 2)],
            CancellationReason: "Ordered to the wrong address."),
        new("Rahul Verma", "Saffron Table", PlacedMinutesAgo: 45, [new("Veg Biryani", 1), new("Masala Chai", 1)],
            ReachedStatus: OrderStatus.Preparing),
        new("Priya Sharma", "Saffron Table", PlacedMinutesAgo: 20, [new("Butter Chicken", 2)]),
    ];

    private static readonly OrderStatus[] ForwardSteps = [OrderStatus.Preparing, OrderStatus.OutForDelivery, OrderStatus.Delivered];

    public async Task SeedAsync(CancellationToken cancellationToken)
    {
        if (await db.Restaurants.AnyAsync(cancellationToken))
        {
            return;
        }

        var now = clock.GetUtcNow();
        var restaurants = new Dictionary<string, Restaurant>();
        var dishes = new Dictionary<(string Restaurant, string Dish), Dish>();
        var customers = new Dictionary<string, Customer>();

        foreach (var sample in SampleRestaurants)
        {
            var restaurant = Restaurant.Create(sample.Name, sample.City, now.AddDays(-sample.JoinedDaysAgo));
            if (sample.IsOpen)
            {
                restaurant.Open();
            }

            db.Restaurants.Add(restaurant);
            restaurants[sample.Name] = restaurant;

            foreach (var item in sample.Dishes)
            {
                var dish = Dish.Create(restaurant.Id, item.Name, item.Description, item.Price, item.Category, item.IsVegetarian);
                if (!item.IsAvailable)
                {
                    dish.MarkUnavailable();
                }

                db.Dishes.Add(dish);
                dishes[(sample.Name, item.Name)] = dish;
            }
        }

        foreach (var (fullName, email, phone) in SampleCustomers)
        {
            var customer = Customer.SignUp(fullName, Email.Create(email), PhoneNumber.Create(phone), now.AddDays(-3));
            db.Customers.Add(customer);
            customers[fullName] = customer;
        }

        var deliveryFeePolicy = deliveryFees.Value.ToPolicy();
        foreach (var sample in SampleOrders)
        {
            var orderedDishes = sample.Lines.Select(line => dishes[(sample.Restaurant, line.Dish)]).ToList();
            var items = sample.Lines.Zip(orderedDishes, (line, dish) => new OrderItem(dish.Id, line.Quantity)).ToList();
            var changedAt = now.AddMinutes(-sample.PlacedMinutesAgo);

            var order = Order.Place(
                customers[sample.Customer].Id, restaurants[sample.Restaurant], items, orderedDishes, deliveryFeePolicy, changedAt);

            // Each step a quarter of an hour after the one before, as a kitchen would move it.
            foreach (var step in ForwardSteps.TakeWhile(step => step <= sample.ReachedStatus))
            {
                changedAt = changedAt.AddMinutes(15);
                order.AdvanceTo(step, changedAt);
            }

            if (sample.CancellationReason is not null)
            {
                order.Cancel(sample.CancellationReason, changedAt.AddMinutes(5));
            }

            db.Orders.Add(order);
        }

        await db.SaveChangesAsync(cancellationToken);
    }

    private sealed record SampleOrder(
        string Customer,
        string Restaurant,
        int PlacedMinutesAgo,
        SampleLine[] Lines,
        OrderStatus ReachedStatus = OrderStatus.Placed,
        string? CancellationReason = null);

    private sealed record SampleLine(string Dish, int Quantity);

    private sealed record SampleRestaurant(string Name, string City, bool IsOpen, int JoinedDaysAgo, SampleDish[] Dishes);

    private sealed record SampleDish(
        string Name,
        string? Description,
        decimal Price,
        DishCategory Category,
        bool IsVegetarian,
        bool IsAvailable = true);
}
