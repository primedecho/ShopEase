using ShopEase.Client.Models;
using ShopEase.Shared.Contracts;

namespace ShopEase.Client.Services;

public class CartStateService
{
    private readonly CartApiService _cartApiService;
    private readonly ICartCache _cartCache;
    private readonly AuthApiService _authApiService;
    private readonly SemaphoreSlim _gate = new(1, 1);
    private string? _userKey;
    private Task? _refreshTask;

    public CartStateService(CartApiService cartApiService, ICartCache cartCache, AuthApiService authApiService)
    {
        _cartApiService = cartApiService;
        _cartCache = cartCache;
        _authApiService = authApiService;
    }

    public event Action? Changed;

    public IReadOnlyList<CartItemDto> Items { get; private set; } = [];

    public decimal Total { get; private set; }

    public int ItemCount => Items.Sum(item => item.Quantity);

    public bool IsBusy { get; private set; }

    public string? ErrorMessage { get; private set; }

    public string? Announcement { get; private set; }

    public async Task ClearAsync()
    {
        if (!string.IsNullOrWhiteSpace(_userKey))
        {
            await _cartCache.ClearAsync(_userKey);
        }

        _userKey = null;
        _refreshTask = null;
        Items = [];
        Total = 0;
        ErrorMessage = null;
        Announcement = null;
        NotifyChanged();
    }

    public void Clear()
    {
        _ = ClearAsync();
    }

    public Task RefreshAsync()
    {
        if (_refreshTask is { IsCompleted: false })
        {
            return _refreshTask;
        }

        _refreshTask = RefreshCoreAsync();
        return _refreshTask;
    }

    private Task RefreshCoreAsync()
    {
        return RunAsync(waitForGate: true, "The cart could not be loaded from the API.", async () =>
        {
            UserDto? user = await _authApiService.GetCurrentUserAsync();
            if (user is null || string.IsNullOrWhiteSpace(user.Email))
            {
                await ClearCacheAndStateAsync();
                return;
            }

            string userKey = Normalize(user.Email);
            if (!string.Equals(_userKey, userKey, StringComparison.Ordinal))
            {
                _userKey = userKey;
                CartDto? cached = await _cartCache.ReadAsync(userKey);
                if (cached is not null)
                {
                    Apply(cached);
                    NotifyChanged();
                }
            }

            CartDto cart = await _cartApiService.GetCartAsync();
            Apply(cart);
            await _cartCache.WriteAsync(userKey, cart);
        });
    }

    public async Task AddProductAsync(Product product)
    {
        await RunAsync(waitForGate: false, "The cart could not be updated. Try again.", async () =>
        {
            CartDto cart = await _cartApiService.AddProductAsync(product.ProductID);
            Apply(cart);
            await PersistAsync(cart);
            Announcement = $"{product.Name} added to cart. Cart total ${Total.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture)}.";
        });
    }

    public async Task RemoveProductAsync(int productId)
    {
        string itemName = Items.FirstOrDefault(item => item.ProductID == productId)?.Name ?? "Item";
        await RunAsync(waitForGate: false, "The cart could not be updated. Try again.", async () =>
        {
            CartDto cart = await _cartApiService.RemoveProductAsync(productId);
            Apply(cart);
            await PersistAsync(cart);
            Announcement = Items.Count == 0
                ? $"{itemName} removed from cart. Your cart is empty."
                : $"{itemName} removed from cart. Cart total ${Total.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture)}.";
        });
    }

    public async Task ApplyServerCartAsync(CartDto cart)
    {
        Apply(cart);
        await PersistAsync(cart);
        NotifyChanged();
    }

    private async Task PersistAsync(CartDto cart)
    {
        if (string.IsNullOrWhiteSpace(_userKey))
        {
            UserDto? user = await _authApiService.GetCurrentUserAsync();
            _userKey = user?.Email is null ? null : Normalize(user.Email);
        }

        if (!string.IsNullOrWhiteSpace(_userKey))
        {
            await _cartCache.WriteAsync(_userKey, cart);
        }
    }

    private async Task ClearCacheAndStateAsync()
    {
        if (!string.IsNullOrWhiteSpace(_userKey))
        {
            await _cartCache.ClearAsync(_userKey);
        }

        _userKey = null;
        Items = [];
        Total = 0;
    }

    private async Task RunAsync(bool waitForGate, string errorMessage, Func<Task> action)
    {
        bool entered = waitForGate
            ? await _gate.WaitAsync(TimeSpan.FromSeconds(15))
            : await _gate.WaitAsync(0);

        if (!entered)
        {
            return;
        }

        IsBusy = true;
        ErrorMessage = null;
        NotifyChanged();

        try
        {
            await action();
        }
        catch (Exception)
        {
            ErrorMessage = errorMessage;
            Announcement = errorMessage;
        }
        finally
        {
            IsBusy = false;
            _gate.Release();
            NotifyChanged();
        }
    }

    private void Apply(CartDto cart)
    {
        Items = cart.Items;
        Total = cart.Total;
    }

    private void NotifyChanged()
    {
        Changed?.Invoke();
    }

    private static string Normalize(string userKey)
    {
        return userKey.Trim().ToLowerInvariant();
    }
}
