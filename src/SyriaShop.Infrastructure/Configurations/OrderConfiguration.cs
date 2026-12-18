using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SyriaShop.Domain;
using SyriaShop.Infrastructure.Identity;

namespace SyriaShop.Infrastructure.Configurations;

public sealed class OrderConfiguration : IEntityTypeConfiguration<Order>
{
    public void Configure(EntityTypeBuilder<Order> builder)
    {
        builder.ToTable("Orders");

        builder.HasKey(o => o.Id);

        builder.HasOne<ApplicationUser>()
            .WithMany()
            .HasForeignKey(o => o.CustomerId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Property(o => o.Status)
            .HasDefaultValue(OrderStatus.Pending)
            .IsConcurrencyToken();

        builder.Property(o => o.PaymentMethod)
            .HasMaxLength(50)
            .HasDefaultValue("CashOnDelivery")
            .IsRequired();

        builder.Property(o => o.Total)
            .HasPrecision(18, 2);

        builder.Property(o => o.ShippingAddressEn)
            .HasMaxLength(500)
            .IsRequired();

        builder.Property(o => o.ShippingAddressAr)
            .HasMaxLength(500)
            .IsRequired();

        builder.Property(o => o.Phone)
            .HasMaxLength(30)
            .IsRequired();

        builder.Property(o => o.Note)
            .HasMaxLength(1000);

        builder.HasMany(o => o.Items)
            .WithOne(i => i.Order)
            .HasForeignKey(i => i.OrderId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Navigation(o => o.Items).UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.HasIndex(o => new { o.CustomerId, o.Status });

        builder.HasIndex(o => o.Status);
    }
}
