using ShopEase.Core.Abstractions;
using ShopEase.Core.Models;

namespace ShopEase.Core.Services;

public class CartService : ICartService
{
    private readonly ICatalogRepository _catalogRepository;
    private readonly ICartRepository _cartRepository;

    public CartService(ICatalogRepository catalogRepository, ICartRepository cartRepository)
    {
        _catalogRepository = catalogRepository;
        _cartRepository = cartRepository;
    }

    public Task<IReadOnlyList<CartLine>> GetCartItemsAsync(string cartKey, CancellationToken cancellationToken = default)
    {
        return _cartRepository.GetItemsAsync(cartKey, cancellationToken);
    }

    public async Task<CartOperationResult> AddProductAsync(string cartKey, int productId, CancellationToken cancellationToken = default)
    {
        if (productId <= 0)
        {
            return CartOperationResult.Failure("Product ID must be a positive integer.");
        }

        Product? product = await _catalogRepository.GetByIdAsync(productId, cancellationToken);
        if (product is null)
        {
            return CartOperationResult.Failure($"Product ID {productId} was not found.");
        }

        Cart cart = await LoadCartAsync(cartKey, cancellationToken);
        CartOperationResult result = cart.AddProduct(Clone(product));
        if (!result.Succeeded)
        {
            return result;
        }

        await _cartRepository.AddProductAsync(cartKey, product, cancellationToken);
        return result;
    }

    public async Task<CartOperationResult> RemoveProductAsync(string cartKey, int productId, CancellationToken cancellationToken = default)
    {
        if (productId <= 0)
        {
            return CartOperationResult.Failure("Product ID must be a positive integer.");
        }

        Cart cart = await LoadCartAsync(cartKey, cancellationToken);
        CartOperationResult result = cart.RemoveProduct(productId);
        if (!result.Succeeded)
        {
            return result;
        }

        bool removed = await _cartRepository.RemoveProductAsync(cartKey, productId, cancellationToken);
        return removed
            ? result
            : CartOperationResult.Failure($"Product ID {productId} was not found in the cart.");
    }

    public async Task<decimal> CalculateTotalAsync(string cartKey, CancellationToken cancellationToken = default)
    {
        Cart cart = await LoadCartAsync(cartKey, cancellationToken);
        return cart.CalculateTotal();
    }

    private async Task<Cart> LoadCartAsync(string cartKey, CancellationToken cancellationToken)
    {
        IReadOnlyList<CartLine> lines = await _cartRepository.GetItemsAsync(cartKey, cancellationToken);
        Cart cart = new();
        foreach (CartLine line in lines)
        {
            for (int i = 0; i < line.Quantity; i++)
            {
                cart.AddProduct(Clone(line.Product));
            }
        }

        return cart;
    }

    private static Product Clone(Product product)
    {
        return new Product
        {
            ProductID = product.ProductID,
            Name = product.Name,
            Price = product.Price,
            Category = product.Category
        };
    }
}
