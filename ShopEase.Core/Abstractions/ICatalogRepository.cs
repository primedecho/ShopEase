using ShopEase.Core.Models;

namespace ShopEase.Core.Abstractions;

public interface ICatalogRepository
{
    Task<IReadOnlyList<Product>> GetAllAsync(CancellationToken cancellationToken = default);

    Task<Product?> GetByIdAsync(int productId, CancellationToken cancellationToken = default);
}
