using Microsoft.EntityFrameworkCore;
using ShopEase.Api.Data;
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
        return await _context.CatalogProducts
            .AsNoTracking()
            .OrderBy(product => product.ProductID)
            .Select(product => new Product
            {
                ProductID = product.ProductID,
                Name = product.Name,
                Price = product.Price,
                Category = product.Category
            })
            .ToListAsync(cancellationToken);
    }

    public async Task<Product?> GetByIdAsync(int productId, CancellationToken cancellationToken = default)
    {
        return await _context.CatalogProducts
            .AsNoTracking()
            .Where(product => product.ProductID == productId)
            .Select(product => new Product
            {
                ProductID = product.ProductID,
                Name = product.Name,
                Price = product.Price,
                Category = product.Category
            })
            .FirstOrDefaultAsync(cancellationToken);
    }
}
