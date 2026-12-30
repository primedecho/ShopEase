using ShopEase.Core.Models;

namespace ShopEase.Tests;

public class CartTests
{
    [Test]
    public void AddProduct_AddsTwoProducts()
    {
        Cart cart = new();

        Assert.That(cart.AddProduct(Laptop()).Succeeded, Is.True);
        Assert.That(cart.AddProduct(Mouse()).Succeeded, Is.True);
        Assert.That(cart.Products, Has.Count.EqualTo(2));
        Assert.That(cart.Products.Select(product => product.ProductID), Is.EqualTo(new[] { 1, 2 }));
    }

    [Test]
    public void RemoveProduct_RemovesOneProduct()
    {
        Cart cart = new();
        cart.AddProduct(Laptop());
        cart.AddProduct(Mouse());

        CartOperationResult result = cart.RemoveProduct(1);

        Assert.That(result.Succeeded, Is.True);
        Assert.That(cart.Products, Has.Count.EqualTo(1));
        Assert.That(cart.Products[0].ProductID, Is.EqualTo(2));
    }

    [Test]
    public void CalculateTotal_SumsDecimalPrices()
    {
        Cart cart = new();
        cart.AddProduct(Laptop());
        cart.AddProduct(Mouse());

        Assert.That(cart.CalculateTotal(), Is.EqualTo(1024.49m));
    }

    [Test]
    public void EmptyCart_HasZeroTotalAndNoItems()
    {
        Cart cart = new();

        Assert.That(cart.Products, Is.Empty);
        Assert.That(cart.CalculateTotal(), Is.EqualTo(0m));

        using StringWriter writer = new();
        TextWriter original = Console.Out;
        Console.SetOut(writer);
        try
        {
            cart.DisplayCartItems();
        }
        finally
        {
            Console.SetOut(original);
        }

        Assert.That(writer.ToString().Trim(), Is.EqualTo("Cart is empty."));
    }

    [Test]
    public void RemoveProduct_RejectsInvalidProductIds()
    {
        Cart cart = new();
        cart.AddProduct(Laptop());

        Assert.That(cart.RemoveProduct(0).Succeeded, Is.False);
        Assert.That(cart.RemoveProduct(-4).Succeeded, Is.False);
        Assert.That(cart.RemoveProduct(99).Succeeded, Is.False);
        Assert.That(cart.Products, Has.Count.EqualTo(1));
    }

    [Test]
    public void AddProduct_RejectsInvalidProductIds()
    {
        Cart cart = new();
        Product invalid = Laptop();
        invalid.ProductID = 0;

        CartOperationResult result = cart.AddProduct(invalid);

        Assert.That(result.Succeeded, Is.False);
        Assert.That(cart.Products, Is.Empty);
    }

    [Test]
    public void CalculateTotal_AvoidsFloatingPointRounding()
    {
        Cart cart = new();
        cart.AddProduct(new Product { ProductID = 10, Name = "A", Price = 10.10m, Category = "Books" });
        cart.AddProduct(new Product { ProductID = 11, Name = "B", Price = 20.20m, Category = "Books" });
        cart.AddProduct(new Product { ProductID = 12, Name = "C", Price = 0.10m, Category = "Books" });

        Assert.That(cart.CalculateTotal(), Is.EqualTo(30.40m));
    }

    [Test]
    public void DuplicateProducts_AreStoredAsSeparateEntriesAndRemovedOneAtATime()
    {
        Cart cart = new();
        cart.AddProduct(Laptop());
        cart.AddProduct(Laptop());

        Assert.That(cart.Products, Has.Count.EqualTo(2));
        Assert.That(cart.CalculateTotal(), Is.EqualTo(1999.98m));

        Assert.That(cart.RemoveProduct(1).Succeeded, Is.True);
        Assert.That(cart.Products, Has.Count.EqualTo(1));
        Assert.That(cart.CalculateTotal(), Is.EqualTo(999.99m));
    }

    private static Product Laptop() => new()
    {
        ProductID = 1,
        Name = "Laptop",
        Price = 999.99m,
        Category = "Electronics"
    };

    private static Product Mouse() => new()
    {
        ProductID = 2,
        Name = "Wireless Mouse",
        Price = 24.50m,
        Category = "Electronics"
    };
}
