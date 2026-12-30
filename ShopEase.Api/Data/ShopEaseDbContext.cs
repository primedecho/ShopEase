using Microsoft.EntityFrameworkCore;
using ShopEase.Api.Data.Entities;

namespace ShopEase.Api.Data;

public class ShopEaseDbContext : DbContext
{
    public ShopEaseDbContext(DbContextOptions<ShopEaseDbContext> options)
        : base(options)
    {
    }

    public DbSet<CatalogProductEntity> CatalogProducts => Set<CatalogProductEntity>();

    public DbSet<CartItemEntity> CartItems => Set<CartItemEntity>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<CatalogProductEntity>(entity =>
        {
            entity.ToTable("CatalogProducts");
            entity.HasKey(product => product.ProductID);
            entity.Property(product => product.Price).HasPrecision(18, 2);
            entity.HasIndex(product => product.Category);
            entity.HasIndex(product => product.Name);
        });

        modelBuilder.Entity<CartItemEntity>(entity =>
        {
            entity.ToTable("Products");
            entity.HasKey(item => item.CartItemId);
            entity.Property(item => item.UnitPrice).HasPrecision(18, 2);
            entity.HasIndex(item => item.CartKey);
            entity.HasIndex(item => new { item.CartKey, item.ProductID }).IsUnique();
            entity.HasOne(item => item.CatalogProduct)
                .WithMany(product => product.CartItems)
                .HasForeignKey(item => item.ProductID)
                .OnDelete(DeleteBehavior.Restrict);
        });
    }
}
