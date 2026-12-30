using ShopEase.Core.Models;

namespace ShopEase.Core.Services;

public interface ICatalogService
{
    Task<IReadOnlyList<Product>> GetProductsAsync(CancellationToken cancellationToken = default);

    Task<Product?> GetProductByIdAsync(int productId, CancellationToken cancellationToken = default);
}
