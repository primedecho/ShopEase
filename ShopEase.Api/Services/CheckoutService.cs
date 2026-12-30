using Microsoft.EntityFrameworkCore;
using ShopEase.Api.Data;
using ShopEase.Api.Data.Entities;
using ShopEase.Shared.Contracts;

namespace ShopEase.Api.Services;

public class CheckoutService
{
    private readonly ShopEaseDbContext _context;

    public CheckoutService(ShopEaseDbContext context)
    {
        _context = context;
    }

    public async Task<OrderDto?> GetOrderAsync(string userId, int orderId, CancellationToken cancellationToken = default)
    {
        return await _context.Orders
            .AsNoTracking()
            .Where(order => order.OrderId == orderId && order.UserId == userId)
            .Select(order => new OrderDto
            {
                OrderId = order.OrderId,
                CreatedUtc = order.CreatedUtc,
                Total = order.Total,
                IsDemonstration = order.IsDemonstration,
                Items = order.Items
                    .OrderBy(item => item.OrderItemId)
                    .Select(item => new OrderItemDto
                    {
                        ProductID = item.ProductID,
                        Name = item.Name,
                        Quantity = item.Quantity,
                        UnitPrice = item.UnitPrice,
                        LineTotal = item.LineTotal
                    })
                    .ToList()
            })
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<(OrderDto? Order, string? Error)> CheckoutAsync(string userId, CancellationToken cancellationToken = default)
    {
        await using var transaction = await _context.Database.BeginTransactionAsync(cancellationToken);

        List<CartItemEntity> cartItems = await _context.CartItems
            .Where(item => item.UserId == userId)
            .OrderBy(item => item.CartItemId)
            .ToListAsync(cancellationToken);

        if (cartItems.Count == 0)
        {
            return (null, "The cart is empty.");
        }

        int[] productIds = cartItems.Select(item => item.ProductID).Distinct().ToArray();
        Dictionary<int, CatalogProductEntity> catalogue = await _context.CatalogProducts
            .AsNoTracking()
            .Where(product => productIds.Contains(product.ProductID))
            .ToDictionaryAsync(product => product.ProductID, cancellationToken);

        var order = new OrderEntity
        {
            UserId = userId,
            CreatedUtc = DateTime.UtcNow,
            IsDemonstration = true
        };

        foreach (CartItemEntity cartItem in cartItems)
        {
            if (!catalogue.TryGetValue(cartItem.ProductID, out CatalogProductEntity? product))
            {
                return (null, $"Product ID {cartItem.ProductID} was not found.");
            }

            decimal unitPrice = product.Price;
            order.Items.Add(new OrderItemEntity
            {
                ProductID = product.ProductID,
                Name = product.Name,
                Quantity = cartItem.Quantity,
                UnitPrice = unitPrice,
                LineTotal = unitPrice * cartItem.Quantity
            });
        }

        order.Total = order.Items.Sum(item => item.LineTotal);
        _context.Orders.Add(order);
        _context.CartItems.RemoveRange(cartItems);
        await _context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return (ToDto(order), null);
    }

    private static OrderDto ToDto(OrderEntity order)
    {
        return new OrderDto
        {
            OrderId = order.OrderId,
            CreatedUtc = order.CreatedUtc,
            Total = order.Total,
            IsDemonstration = order.IsDemonstration,
            Items = order.Items
                .OrderBy(item => item.OrderItemId)
                .Select(item => new OrderItemDto
                {
                    ProductID = item.ProductID,
                    Name = item.Name,
                    Quantity = item.Quantity,
                    UnitPrice = item.UnitPrice,
                    LineTotal = item.LineTotal
                })
                .ToList()
        };
    }
}
