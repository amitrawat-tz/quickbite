using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using QuickBite.Domain.Customers;
using QuickBite.Domain.Dishes;
using QuickBite.Domain.Orders;
using QuickBite.Domain.Restaurants;

namespace QuickBite.Infrastructure.Orders;

internal sealed class OrderConfiguration : IEntityTypeConfiguration<Order>
{
    public void Configure(EntityTypeBuilder<Order> builder)
    {
        builder.ToTable("orders", t =>
        {
            t.HasCheckConstraint("ck_orders_total", "total = subtotal + delivery_fee");

            // Cancellation details only on a cancelled order, and both or neither. Orders cancelled before
            // the details were recorded have neither.
            t.HasCheckConstraint(
                "ck_orders_cancellation_details",
                "(cancellation_reason IS NULL AND cancelled_at IS NULL) OR " +
                "(status = 'Cancelled' AND cancellation_reason IS NOT NULL AND cancelled_at IS NOT NULL)");
        });
        builder.HasKey(o => o.Id);
        builder.Property(o => o.Id).ValueGeneratedNever();
        builder.Property(o => o.Status).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(o => o.PlacedAt).IsRequired();
        builder.Property(o => o.StatusChangedAt).IsRequired();
        builder.Property(o => o.CancellationReason).HasMaxLength(Order.CancellationReasonMaxLength);

        builder.ComplexProperty(o => o.Subtotal, money =>
            money.Property(m => m.Amount).HasColumnName("subtotal").HasPrecision(12, 2).IsRequired());
        builder.ComplexProperty(o => o.DeliveryFee, money =>
            money.Property(m => m.Amount).HasColumnName("delivery_fee").HasPrecision(10, 2).IsRequired());
        builder.ComplexProperty(o => o.Total, money =>
            money.Property(m => m.Amount).HasColumnName("total").HasPrecision(12, 2).IsRequired());

        // PostgreSQL's xmin system column changes on every update, so it works as a concurrency token
        // without adding a column. A shadow property keeps it out of the domain model.
        builder.Property<uint>("Version").IsRowVersion();

        builder.HasOne<Customer>().WithMany().HasForeignKey(o => o.CustomerId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Restaurant>().WithMany().HasForeignKey(o => o.RestaurantId).OnDelete(DeleteBehavior.Restrict);

        // Serves the order history: one customer's orders, newest first.
        builder.HasIndex(o => new { o.CustomerId, o.PlacedAt }).IsDescending(false, true);

        // Serves a restaurant's incoming orders, newest first (and oldest first, read backwards).
        builder.HasIndex(o => new { o.RestaurantId, o.PlacedAt }).IsDescending(false, true);

        builder.HasMany(o => o.Lines).WithOne().HasForeignKey("OrderId").OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(o => o.Lines).AutoInclude();
    }
}

internal sealed class OrderLineConfiguration : IEntityTypeConfiguration<OrderLine>
{
    public void Configure(EntityTypeBuilder<OrderLine> builder)
    {
        builder.ToTable("order_lines", t => t.HasCheckConstraint("ck_order_lines_quantity", "quantity BETWEEN 1 AND 10"));

        // The composite key also makes "the same dish twice in one order" impossible in the database.
        builder.Property<Guid>("OrderId");
        builder.HasKey("OrderId", nameof(OrderLine.DishId));

        builder.Property(l => l.DishName).HasMaxLength(Dish.NameMaxLength).IsRequired();
        builder.Property(l => l.Quantity).IsRequired();
        builder.ComplexProperty(l => l.UnitPrice, money =>
            money.Property(m => m.Amount).HasColumnName("unit_price").HasPrecision(10, 2).IsRequired());
        builder.ComplexProperty(l => l.LineTotal, money =>
            money.Property(m => m.Amount).HasColumnName("line_total").HasPrecision(12, 2).IsRequired());

        builder.HasOne<Dish>().WithMany().HasForeignKey(l => l.DishId).OnDelete(DeleteBehavior.Restrict);
    }
}
