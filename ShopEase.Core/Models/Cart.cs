using System.Globalization;

namespace ShopEase.Core.Models;

/// <summary>
/// In-memory shopping cart. Adding the same product more than once stores another
/// <see cref="Product"/> entry. <see cref="RemoveProduct(int)"/> removes one matching
/// occurrence. Persistence later maps those repeated entries to a quantity.
/// </summary>
public class Cart
{
    private readonly List<Product> _products = [];

    public IReadOnlyList<Product> Products => _products;

    public CartOperationResult AddProduct(Product product)
    {
        if (product is null)
        {
            return CartOperationResult.Failure("A product is required.");
        }

        if (product.ProductID <= 0)
        {
            return CartOperationResult.Failure("Product ID must be a positive integer.");
        }

        if (string.IsNullOrWhiteSpace(product.Name))
        {
            return CartOperationResult.Failure("Product name is required.");
        }

        if (product.Price < 0)
        {
            return CartOperationResult.Failure("Product price cannot be negative.");
        }

        _products.Add(product);
        return CartOperationResult.Success($"Added {product.Name} to the cart.");
    }

    public CartOperationResult RemoveProduct(int productId)
    {
        if (productId <= 0)
        {
            return CartOperationResult.Failure("Product ID must be a positive integer.");
        }

        int index = _products.FindIndex(product => product.ProductID == productId);
        if (index < 0)
        {
            return CartOperationResult.Failure($"Product ID {productId} was not found in the cart.");
        }

        Product removed = _products[index];
        _products.RemoveAt(index);
        return CartOperationResult.Success($"Removed {removed.Name} from the cart.");
    }

    public void DisplayCartItems()
    {
        if (_products.Count == 0)
        {
            Console.WriteLine("Cart is empty.");
            return;
        }

        foreach (Product product in _products)
        {
            product.PrintDetails();
        }

        string formattedTotal = CalculateTotal().ToString("0.00", CultureInfo.InvariantCulture);
        Console.WriteLine($"Total: ${formattedTotal}");
    }

    public decimal CalculateTotal()
    {
        decimal total = 0m;
        foreach (Product product in _products)
        {
            total += product.Price;
        }

        return total;
    }
}
