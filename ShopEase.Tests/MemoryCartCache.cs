using ShopEase.Client.Services;
using ShopEase.Shared.Contracts;

namespace ShopEase.Tests;

internal sealed class MemoryCartCache : ICartCache
{
    private readonly Dictionary<string, CartDto> _store = new(StringComparer.OrdinalIgnoreCase);

    public Task<CartDto?> ReadAsync(string userKey, CancellationToken cancellationToken = default)
    {
        _store.TryGetValue(userKey, out CartDto? cart);
        return Task.FromResult(cart);
    }

    public Task WriteAsync(string userKey, CartDto cart, CancellationToken cancellationToken = default)
    {
        _store[userKey] = cart;
        return Task.CompletedTask;
    }

    public Task ClearAsync(string userKey, CancellationToken cancellationToken = default)
    {
        _store.Remove(userKey);
        return Task.CompletedTask;
    }

    public bool Contains(string userKey) => _store.ContainsKey(userKey);
}
