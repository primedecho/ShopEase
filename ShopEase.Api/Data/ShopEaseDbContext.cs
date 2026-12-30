using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using ShopEase.Api.Data.Entities;

namespace ShopEase.Api.Data;

public class ShopEaseDbContext : IdentityDbContext<IdentityUser>
{
    public ShopEaseDbContext(DbContextOptions<ShopEaseDbContext> options)
        : base(options)
    {
    }

    public DbSet<CatalogProductEntity> CatalogProducts => Set<CatalogProductEntity>();

    public DbSet<CartItemEntity> CartItems => Set<CartItemEntity>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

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
            entity.Property(item => item.UserId).HasMaxLength(255).IsRequired();
            entity.HasIndex(item => item.UserId);
            entity.HasIndex(item => new { item.UserId, item.ProductID }).IsUnique();
            entity.HasOne(item => item.CatalogProduct)
                .WithMany(product => product.CartItems)
                .HasForeignKey(item => item.ProductID)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<IdentityUser>()
                .WithMany()
                .HasForeignKey(item => item.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        });
    }
}
