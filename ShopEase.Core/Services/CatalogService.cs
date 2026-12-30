using ShopEase.Core.Abstractions;
using ShopEase.Core.Models;

namespace ShopEase.Core.Services;

public class CatalogService : ICatalogService
{
    private readonly ICatalogRepository _catalogRepository;

    public CatalogService(ICatalogRepository catalogRepository)
    {
        _catalogRepository = catalogRepository;
    }

    public Task<IReadOnlyList<Product>> GetProductsAsync(CancellationToken cancellationToken = default)
    {
        return _catalogRepository.GetAllAsync(cancellationToken);
    }

    public Task<Product?> GetProductByIdAsync(int productId, CancellationToken cancellationToken = default)
    {
        if (productId <= 0)
        {
            return Task.FromResult<Product?>(null);
        }

        return _catalogRepository.GetByIdAsync(productId, cancellationToken);
    }
}
