using ShopEase.Core.Models;

namespace ShopEase.Tests;

public class ProductTests
{
    [Test]
    public void FormatDetails_UsesRequiredLayoutAndDecimalPrice()
    {
        Product product = new()
        {
            ProductID = 1,
            Name = "Laptop",
            Price = 999.99m,
            Category = "Electronics"
        };

        Assert.That(
            product.FormatDetails(),
            Is.EqualTo("Product: Laptop | Price: $999.99 | Category: Electronics"));
    }

    [Test]
    public void PrintDetails_WritesFormattedProductLine()
    {
        Product product = new()
        {
            ProductID = 1,
            Name = "Laptop",
            Price = 999.99m,
            Category = "Electronics"
        };

        using StringWriter writer = new();
        TextWriter original = Console.Out;
        Console.SetOut(writer);

        try
        {
            product.PrintDetails();
        }
        finally
        {
            Console.SetOut(original);
        }

        Assert.That(
            writer.ToString().Trim(),
            Is.EqualTo("Product: Laptop | Price: $999.99 | Category: Electronics"));
    }
}
