using ShopEase.Shared.Contracts;

namespace ShopEase.Client.Services;

public interface ICartCache
{
    Task<CartDto?> ReadAsync(string userKey, CancellationToken cancellationToken = default);

    Task WriteAsync(string userKey, CartDto cart, CancellationToken cancellationToken = default);

    Task ClearAsync(string userKey, CancellationToken cancellationToken = default);
}
