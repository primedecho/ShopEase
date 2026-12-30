using Microsoft.EntityFrameworkCore;
using ShopEase.Api.Data.Entities;

namespace ShopEase.Api.Data;

public static class CatalogSeeder
{
    public static async Task SeedAsync(ShopEaseDbContext context, CancellationToken cancellationToken = default)
    {
        if (await context.CatalogProducts.AnyAsync(cancellationToken))
        {
            return;
        }

        context.CatalogProducts.AddRange(
            Create(1, "Laptop", 999.99m, "Electronics"),
            Create(2, "Wireless Mouse", 24.50m, "Electronics"),
            Create(3, "USB-C Hub", 39.95m, "Electronics"),
            Create(4, "Noise-Cancelling Headphones", 179.00m, "Electronics"),
            Create(5, "The Pragmatic Programmer", 42.00m, "Books"),
            Create(6, "Clean Architecture", 37.50m, "Books"),
            Create(7, "Ceramic Mug", 12.25m, "Home"),
            Create(8, "Desk Lamp", 34.80m, "Home"),
            Create(9, "Cotton T-Shirt", 18.00m, "Clothing"),
            Create(10, "Running Shoes", 89.99m, "Clothing"),
            Create(11, "Yoga Mat", 29.40m, "Sports"),
            Create(12, "Stainless Water Bottle", 16.75m, "Sports"),
            Create(13, "Mechanical Keyboard", 119.00m, "Electronics"),
            Create(14, "Notebook Set", 9.60m, "Books"));

        await context.SaveChangesAsync(cancellationToken);
    }

    private static CatalogProductEntity Create(int productId, string name, decimal price, string category)
    {
        return new CatalogProductEntity
        {
            ProductID = productId,
            Name = name,
            Price = price,
            Category = category
        };
    }
}
