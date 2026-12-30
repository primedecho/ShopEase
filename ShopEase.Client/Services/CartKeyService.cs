using Microsoft.JSInterop;

namespace ShopEase.Client.Services;

public class CartKeyService
{
    public const string StorageKey = "ShopEase.DevelopmentCart";
    private readonly IJSRuntime _jsRuntime;
    private string? _cartKey;

    public CartKeyService(IJSRuntime jsRuntime)
    {
        _jsRuntime = jsRuntime;
    }

    public async Task<string> GetOrCreateAsync()
    {
        if (!string.IsNullOrWhiteSpace(_cartKey))
        {
            return _cartKey;
        }

        string? stored = null;
        try
        {
            stored = await _jsRuntime.InvokeAsync<string?>("shopEaseStorage.get", StorageKey);
        }
        catch (JSException)
        {
            stored = null;
        }
        catch (InvalidOperationException)
        {
            stored = null;
        }

        if (IsValid(stored))
        {
            _cartKey = stored;
            return _cartKey!;
        }

        _cartKey = Guid.NewGuid().ToString("N");
        try
        {
            await _jsRuntime.InvokeVoidAsync("shopEaseStorage.set", StorageKey, _cartKey);
        }
        catch (JSException)
        {
            // Keep the in-memory key if browser storage is unavailable.
        }
        catch (InvalidOperationException)
        {
            // Keep the in-memory key during prerender or tests without JS.
        }

        return _cartKey;
    }

    private static bool IsValid(string? cartKey)
    {
        return !string.IsNullOrWhiteSpace(cartKey)
            && cartKey.Length is >= 8 and <= 64
            && cartKey.All(character => char.IsLetterOrDigit(character) || character is '_' or '-');
    }
}
