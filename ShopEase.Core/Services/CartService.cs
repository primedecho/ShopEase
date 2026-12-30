using ShopEase.Core.Abstractions;
using ShopEase.Core.Models;

namespace ShopEase.Core.Services;

public class CartService : ICartService
{
    public const int MaxQuantityPerProduct = 99;

    private readonly ICatalogRepository _catalogRepository;
    private readonly ICartRepository _cartRepository;

    public CartService(ICatalogRepository catalogRepository, ICartRepository cartRepository)
    {
        _catalogRepository = catalogRepository;
        _cartRepository = cartRepository;
    }

    public Task<IReadOnlyList<CartLine>> GetCartItemsAsync(string userId, CancellationToken cancellationToken = default)
    {
        return _cartRepository.GetItemsAsync(userId, cancellationToken);
    }

    public async Task<CartOperationResult> AddProductAsync(
        string userId,
        int productId,
        int quantity = 1,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(userId))
        {
            return CartOperationResult.Failure("An authenticated user is required.");
        }

        if (productId <= 0)
        {
            return CartOperationResult.Failure("Product ID must be a positive integer.");
        }

        if (quantity is < 1 or > MaxQuantityPerProduct)
        {
            return CartOperationResult.Failure($"Quantity must be between 1 and {MaxQuantityPerProduct}.");
        }

        Product? product = await _catalogRepository.GetByIdAsync(productId, cancellationToken);
        if (product is null)
        {
            return CartOperationResult.Failure($"Product ID {productId} was not found.");
        }

        IReadOnlyList<CartLine> existingItems = await _cartRepository.GetItemsAsync(userId, cancellationToken);
        int existingQuantity = existingItems.FirstOrDefault(item => item.Product.ProductID == productId)?.Quantity ?? 0;
        if (existingQuantity + quantity > MaxQuantityPerProduct)
        {
            return CartOperationResult.Failure($"Quantity must be between 1 and {MaxQuantityPerProduct}.");
        }

        Cart cart = await LoadCartAsync(userId, cancellationToken);
        for (int i = 0; i < quantity; i++)
        {
            CartOperationResult result = cart.AddProduct(Clone(product));
            if (!result.Succeeded)
            {
                return result;
            }
        }

        await _cartRepository.AddProductAsync(userId, product, quantity, cancellationToken);
        return CartOperationResult.Success($"Added {product.Name} to the cart.");
    }

    public async Task<CartOperationResult> RemoveProductAsync(string userId, int productId, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(userId))
        {
            return CartOperationResult.Failure("An authenticated user is required.");
        }

        if (productId <= 0)
        {
            return CartOperationResult.Failure("Product ID must be a positive integer.");
        }

        Cart cart = await LoadCartAsync(userId, cancellationToken);
        CartOperationResult result = cart.RemoveProduct(productId);
        if (!result.Succeeded)
        {
            return result;
        }

        bool removed = await _cartRepository.RemoveProductAsync(userId, productId, cancellationToken);
        return removed
            ? result
            : CartOperationResult.Failure($"Product ID {productId} was not found in the cart.");
    }

    public async Task<decimal> CalculateTotalAsync(string userId, CancellationToken cancellationToken = default)
    {
        Cart cart = await LoadCartAsync(userId, cancellationToken);
        return cart.CalculateTotal();
    }

    private async Task<Cart> LoadCartAsync(string userId, CancellationToken cancellationToken)
    {
        IReadOnlyList<CartLine> lines = await _cartRepository.GetItemsAsync(userId, cancellationToken);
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
