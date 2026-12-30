using ShopEase.Core.Models;

namespace ShopEase.Core.Abstractions;

public interface ICartRepository
{
    Task<IReadOnlyList<CartLine>> GetItemsAsync(string cartKey, CancellationToken cancellationToken = default);

    Task AddProductAsync(string cartKey, Product product, CancellationToken cancellationToken = default);

    Task<bool> RemoveProductAsync(string cartKey, int productId, CancellationToken cancellationToken = default);
}
