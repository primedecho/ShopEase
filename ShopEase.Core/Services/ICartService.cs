using ShopEase.Core.Models;

namespace ShopEase.Core.Services;

public interface ICartService
{
    Task<IReadOnlyList<CartLine>> GetCartItemsAsync(string cartKey, CancellationToken cancellationToken = default);

    Task<CartOperationResult> AddProductAsync(string cartKey, int productId, CancellationToken cancellationToken = default);

    Task<CartOperationResult> RemoveProductAsync(string cartKey, int productId, CancellationToken cancellationToken = default);

    Task<decimal> CalculateTotalAsync(string cartKey, CancellationToken cancellationToken = default);
}
