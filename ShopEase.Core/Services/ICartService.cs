using ShopEase.Core.Models;

namespace ShopEase.Core.Services;

public interface ICartService
{
    Task<IReadOnlyList<CartLine>> GetCartItemsAsync(string userId, CancellationToken cancellationToken = default);

    Task<CartOperationResult> AddProductAsync(string userId, int productId, int quantity = 1, CancellationToken cancellationToken = default);

    Task<CartOperationResult> RemoveProductAsync(string userId, int productId, CancellationToken cancellationToken = default);

    Task<decimal> CalculateTotalAsync(string userId, CancellationToken cancellationToken = default);
}
