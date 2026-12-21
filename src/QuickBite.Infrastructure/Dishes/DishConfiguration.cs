using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using QuickBite.Domain.Dishes;
using QuickBite.Domain.Restaurants;

namespace QuickBite.Infrastructure.Dishes;

internal sealed class DishConfiguration : IEntityTypeConfiguration<Dish>
{
    public void Configure(EntityTypeBuilder<Dish> builder)
    {
        builder.ToTable("dishes", t => t.HasCheckConstraint("ck_dishes_price_range", "price > 0 AND price <= 10000"));
        builder.HasKey(d => d.Id);
        builder.Property(d => d.Id).ValueGeneratedNever();
        builder.Property(d => d.Name).HasMaxLength(Dish.NameMaxLength).IsRequired();
        builder.Property(d => d.Description).HasMaxLength(Dish.DescriptionMaxLength);
        builder.Property(d => d.Category).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(d => d.IsAvailable).IsRequired();
        builder.Property(d => d.IsVegetarian).IsRequired();

        // A complex type rather than a value converter, so queries can filter and sort on Price.Amount in SQL.
        builder.ComplexProperty(d => d.Price, price =>
            price.Property(m => m.Amount).HasColumnName("price").HasPrecision(10, 2).IsRequired());

        builder.HasOne<Restaurant>()
            .WithMany()
            .HasForeignKey(d => d.RestaurantId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(d => new { d.RestaurantId, d.Name });
    }
}
