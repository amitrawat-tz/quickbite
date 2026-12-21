using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using QuickBite.Domain.Restaurants;

namespace QuickBite.Infrastructure.Restaurants;

internal sealed class RestaurantConfiguration : IEntityTypeConfiguration<Restaurant>
{
    public void Configure(EntityTypeBuilder<Restaurant> builder)
    {
        builder.ToTable("restaurants");
        builder.HasKey(r => r.Id);
        builder.Property(r => r.Id).ValueGeneratedNever();
        builder.Property(r => r.Name).HasMaxLength(Restaurant.NameMaxLength).IsRequired();
        builder.Property(r => r.City).HasMaxLength(Restaurant.CityMaxLength).IsRequired();
        builder.Property(r => r.IsOpen).IsRequired();
        builder.Property(r => r.JoinedAt).IsRequired();
    }
}
