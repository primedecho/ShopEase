using System.Text.Json;
using Microsoft.JSInterop;
using ShopEase.Shared.Contracts;

namespace ShopEase.Client.Services;

public class LocalStorageCartCache : ICartCache
{
    private const string KeyPrefix = "ShopEase.Cart.";
    private readonly IJSRuntime _jsRuntime;

    public LocalStorageCartCache(IJSRuntime jsRuntime)
    {
        _jsRuntime = jsRuntime;
    }

    public async Task<CartDto?> ReadAsync(string userKey, CancellationToken cancellationToken = default)
    {
        try
        {
            string? json = await _jsRuntime.InvokeAsync<string?>("shopEaseCartStorage.get", cancellationToken, StorageKey(userKey));
            if (string.IsNullOrWhiteSpace(json))
            {
                return null;
            }

            CachedCart? cached = JsonSerializer.Deserialize<CachedCart>(json);
            if (cached is null
                || !string.Equals(cached.UserKey, userKey, StringComparison.OrdinalIgnoreCase)
                || cached.SavedAtUtc < DateTime.UtcNow.AddDays(-7))
            {
                await ClearAsync(userKey, cancellationToken);
                return null;
            }

            return new CartDto
            {
                Items = cached.Items ?? [],
                Total = cached.Total
            };
        }
        catch (Exception)
        {
            await ClearAsync(userKey, cancellationToken);
            return null;
        }
    }

    public async Task WriteAsync(string userKey, CartDto cart, CancellationToken cancellationToken = default)
    {
        try
        {
            var cached = new CachedCart
            {
                UserKey = userKey,
                SavedAtUtc = DateTime.UtcNow,
                Items = cart.Items.ToList(),
                Total = cart.Total
            };
            string json = JsonSerializer.Serialize(cached);
            await _jsRuntime.InvokeVoidAsync("shopEaseCartStorage.set", cancellationToken, StorageKey(userKey), json);
        }
        catch (Exception)
        {
            // Cached state is optional. The API cart remains authoritative.
        }
    }

    public async Task ClearAsync(string userKey, CancellationToken cancellationToken = default)
    {
        try
        {
            await _jsRuntime.InvokeVoidAsync("shopEaseCartStorage.remove", cancellationToken, StorageKey(userKey));
        }
        catch (Exception)
        {
            // Ignore storage failures during logout or invalid cache cleanup.
        }
    }

    private static string StorageKey(string userKey)
    {
        return KeyPrefix + userKey.Trim().ToLowerInvariant();
    }

    private sealed class CachedCart
    {
        public string UserKey { get; set; } = string.Empty;

        public DateTime SavedAtUtc { get; set; }

        public List<CartItemDto>? Items { get; set; }

        public decimal Total { get; set; }
    }
}
