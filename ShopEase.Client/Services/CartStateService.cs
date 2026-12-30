using ShopEase.Client.Models;
using ShopEase.Shared.Contracts;

namespace ShopEase.Client.Services;

public class CartStateService
{
    private readonly CartApiService _cartApiService;
    private readonly SemaphoreSlim _gate = new(1, 1);

    public CartStateService(CartApiService cartApiService)
    {
        _cartApiService = cartApiService;
    }

    public event Action? Changed;

    public IReadOnlyList<CartItemDto> Items { get; private set; } = [];

    public decimal Total { get; private set; }

    public int ItemCount => Items.Sum(item => item.Quantity);

    public bool IsBusy { get; private set; }

    public string? ErrorMessage { get; private set; }

    public string? Announcement { get; private set; }

    public void Clear()
    {
        Items = [];
        Total = 0;
        ErrorMessage = null;
        Announcement = null;
        NotifyChanged();
    }

    public async Task RefreshAsync()
    {
        await RunAsync(waitForGate: true, "The cart could not be loaded from the API.", async () =>
        {
            Apply(await _cartApiService.GetCartAsync());
        });
    }

    public async Task AddProductAsync(Product product)
    {
        await RunAsync(waitForGate: false, "The cart could not be updated. Try again.", async () =>
        {
            Apply(await _cartApiService.AddProductAsync(product.ProductID));
            Announcement = $"{product.Name} added to cart. Cart total ${Total.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture)}.";
        });
    }

    public async Task RemoveProductAsync(int productId)
    {
        string itemName = Items.FirstOrDefault(item => item.ProductID == productId)?.Name ?? "Item";
        await RunAsync(waitForGate: false, "The cart could not be updated. Try again.", async () =>
        {
            Apply(await _cartApiService.RemoveProductAsync(productId));
            Announcement = Items.Count == 0
                ? $"{itemName} removed from cart. Your cart is empty."
                : $"{itemName} removed from cart. Cart total ${Total.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture)}.";
        });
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
}
