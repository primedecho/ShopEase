using ShopEase.Core.Models;

namespace ShopEase.Tests;

public class CartDemonstration
{
    [Test]
    public void AddsTwoProducts_RemovesOne_DisplaysContentsAndTotal()
    {
        Cart cart = new();
        Product laptop = new()
        {
            ProductID = 1,
            Name = "Laptop",
            Price = 999.99m,
            Category = "Electronics"
        };
        Product mouse = new()
        {
            ProductID = 2,
            Name = "Wireless Mouse",
            Price = 24.50m,
            Category = "Electronics"
        };

        cart.AddProduct(laptop);
        cart.AddProduct(mouse);
        cart.RemoveProduct(laptop.ProductID);

        using StringWriter writer = new();
        TextWriter original = Console.Out;
        Console.SetOut(writer);
        try
        {
            Console.WriteLine("ShopEase cart demonstration");
            cart.DisplayCartItems();
        }
        finally
        {
            Console.SetOut(original);
        }

        string output = writer.ToString();
        TestContext.Out.WriteLine(output);

        Assert.That(cart.Products, Has.Count.EqualTo(1));
        Assert.That(cart.Products[0].Name, Is.EqualTo("Wireless Mouse"));
        Assert.That(cart.CalculateTotal(), Is.EqualTo(24.50m));
        Assert.That(output, Does.Contain("Product: Wireless Mouse | Price: $24.50 | Category: Electronics"));
        Assert.That(output, Does.Contain("Total: $24.50"));
        Assert.That(output, Does.Not.Contain("Laptop"));
    }
}
