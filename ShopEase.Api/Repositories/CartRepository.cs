using Microsoft.EntityFrameworkCore;
using ShopEase.Api.Data;
using ShopEase.Api.Data.Entities;
using ShopEase.Core.Abstractions;
using ShopEase.Core.Models;

namespace ShopEase.Api.Repositories;

public class CartRepository : ICartRepository
{
    private readonly ShopEaseDbContext _context;

    public CartRepository(ShopEaseDbContext context)
    {
        _context = context;
    }

    public async Task<IReadOnlyList<CartLine>> GetItemsAsync(string userId, CancellationToken cancellationToken = default)
    {
        List<CartItemEntity> items = await _context.CartItems
            .AsNoTracking()
            .Include(item => item.CatalogProduct)
            .Where(item => item.UserId == userId)
            .OrderBy(item => item.CartItemId)
            .ToListAsync(cancellationToken);

        return items.Select(item => new CartLine
        {
            Product = new Product
            {
                ProductID = item.CatalogProduct.ProductID,
                Name = item.CatalogProduct.Name,
                Price = item.UnitPrice,
                Category = item.CatalogProduct.Category
            },
            Quantity = item.Quantity
        }).ToList();
    }

    public async Task AddProductAsync(string userId, Product product, int quantity, CancellationToken cancellationToken = default)
    {
        CartItemEntity? existing = await _context.CartItems
            .FirstOrDefaultAsync(
                item => item.UserId == userId && item.ProductID == product.ProductID,
                cancellationToken);

        if (existing is null)
        {
            _context.CartItems.Add(new CartItemEntity
            {
                UserId = userId,
                ProductID = product.ProductID,
                Quantity = quantity,
                UnitPrice = product.Price
            });
        }
        else
        {
            existing.Quantity += quantity;
            existing.UnitPrice = product.Price;
        }

        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task<bool> RemoveProductAsync(string userId, int productId, CancellationToken cancellationToken = default)
    {
        CartItemEntity? existing = await _context.CartItems
            .FirstOrDefaultAsync(
                item => item.UserId == userId && item.ProductID == productId,
                cancellationToken);

        if (existing is null)
        {
            return false;
        }

        if (existing.Quantity > 1)
        {
            existing.Quantity -= 1;
        }
        else
        {
            _context.CartItems.Remove(existing);
        }

        await _context.SaveChangesAsync(cancellationToken);
        return true;
    }
}
