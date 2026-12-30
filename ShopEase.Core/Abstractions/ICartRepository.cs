using ShopEase.Core.Models;

namespace ShopEase.Core.Abstractions;

public interface ICartRepository
{
    Task<IReadOnlyList<CartLine>> GetItemsAsync(string userId, CancellationToken cancellationToken = default);

    Task AddProductAsync(string userId, Product product, int quantity, CancellationToken cancellationToken = default);

    Task<bool> RemoveProductAsync(string userId, int productId, CancellationToken cancellationToken = default);
}
