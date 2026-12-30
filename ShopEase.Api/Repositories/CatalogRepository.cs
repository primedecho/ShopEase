using Microsoft.EntityFrameworkCore;
using ShopEase.Api.Data;
using ShopEase.Api.Data.Entities;
using ShopEase.Core.Abstractions;
using ShopEase.Core.Models;

namespace ShopEase.Api.Repositories;

public class CatalogRepository : ICatalogRepository
{
    private readonly ShopEaseDbContext _context;

    public CatalogRepository(ShopEaseDbContext context)
    {
        _context = context;
    }

    public async Task<IReadOnlyList<Product>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        List<CatalogProductEntity> products = await _context.CatalogProducts
            .AsNoTracking()
            .OrderBy(product => product.ProductID)
            .ToListAsync(cancellationToken);

        return products.Select(Map).ToList();
    }

    public async Task<Product?> GetByIdAsync(int productId, CancellationToken cancellationToken = default)
    {
        CatalogProductEntity? product = await _context.CatalogProducts
            .AsNoTracking()
            .FirstOrDefaultAsync(item => item.ProductID == productId, cancellationToken);

        return product is null ? null : Map(product);
    }

    private static Product Map(CatalogProductEntity entity)
    {
        return new Product
        {
            ProductID = entity.ProductID,
            Name = entity.Name,
            Price = entity.Price,
            Category = entity.Category
        };
    }
}
