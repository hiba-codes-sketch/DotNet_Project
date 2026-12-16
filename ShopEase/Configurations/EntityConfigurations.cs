using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ShopEase.Models;

namespace ShopEase.Configurations;

// Fluent API: har entity ki database rules yahan alag alag classes mein hain

public class ProductConfiguration : IEntityTypeConfiguration<Product>
{
    public void Configure(EntityTypeBuilder<Product> e)
    {
        e.Property(p => p.Price).HasPrecision(18, 2);
        e.HasIndex(p => p.Name);
        e.HasOne(p => p.Category).WithMany(c => c.Products)
         .HasForeignKey(p => p.CategoryId).OnDelete(DeleteBehavior.Restrict);
        e.Ignore(p => p.AverageRating);
    }
}

public class OrderConfiguration : IEntityTypeConfiguration<Order>
{
    public void Configure(EntityTypeBuilder<Order> e)
    {
        e.Property(o => o.SubTotal).HasPrecision(18, 2);
        e.Property(o => o.ShippingFee).HasPrecision(18, 2);
        e.Property(o => o.Total).HasPrecision(18, 2);
        e.Property(o => o.OrderNumber).HasMaxLength(40);
        e.HasIndex(o => o.OrderNumber).IsUnique();
        e.HasOne(o => o.User).WithMany(u => u.Orders)
         .HasForeignKey(o => o.UserId).OnDelete(DeleteBehavior.Restrict);
    }
}

public class OrderItemConfiguration : IEntityTypeConfiguration<OrderItem>
{
    public void Configure(EntityTypeBuilder<OrderItem> e)
    {
        e.Property(i => i.UnitPrice).HasPrecision(18, 2);
        e.Ignore(i => i.LineTotal);
        e.HasOne(i => i.Product).WithMany()
         .HasForeignKey(i => i.ProductId).OnDelete(DeleteBehavior.Restrict);
    }
}

public class PaymentConfiguration : IEntityTypeConfiguration<Payment>
{
    public void Configure(EntityTypeBuilder<Payment> e)
    {
        e.Property(p => p.Amount).HasPrecision(18, 2);
        e.HasOne(p => p.Order).WithOne(o => o.Payment).HasForeignKey<Payment>(p => p.OrderId);
    }
}

public class CartConfiguration : IEntityTypeConfiguration<Cart>
{
    public void Configure(EntityTypeBuilder<Cart> e)
    {
        e.HasIndex(c => c.UserId).IsUnique();   // har user ka ek hi cart
    }
}

public class CartItemConfiguration : IEntityTypeConfiguration<CartItem>
{
    public void Configure(EntityTypeBuilder<CartItem> e)
    {
        e.HasIndex(i => new { i.CartId, i.ProductId }).IsUnique();
    }
}

public class CustomerProfileConfiguration : IEntityTypeConfiguration<CustomerProfile>
{
    public void Configure(EntityTypeBuilder<CustomerProfile> e)
    {
        e.HasIndex(p => p.UserId).IsUnique();
        e.HasOne(p => p.User).WithOne(u => u.Profile)
         .HasForeignKey<CustomerProfile>(p => p.UserId).OnDelete(DeleteBehavior.Cascade);
    }
}

public class CategoryConfiguration : IEntityTypeConfiguration<Category>
{
    public void Configure(EntityTypeBuilder<Category> e)
    {
        e.HasIndex(c => c.Name).IsUnique();
    }
}

public class ReviewConfiguration : IEntityTypeConfiguration<Review>
{
    public void Configure(EntityTypeBuilder<Review> e)
    {
        e.HasIndex(r => new { r.ProductId, r.UserId }).IsUnique(); // ek user, ek product, ek review
    }
}
