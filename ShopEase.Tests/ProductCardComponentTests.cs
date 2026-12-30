using Bunit;
using Microsoft.AspNetCore.Components;
using ShopEase.Client.Models;
using ShopEase.Client.Pages;

namespace ShopEase.Tests;

public class ProductCardComponentTests : BunitContext
{
    [Test]
    public void ProductCard_RendersNamePriceCategoryAndAddButton()
    {
        var product = new Product
        {
            ProductID = 1,
            Name = "Laptop",
            Price = 999.99m,
            Category = "Electronics",
            ImageUrl = "images/products/1.jpg"
        };

        IRenderedComponent<ProductCard> card = Render<ProductCard>(parameters => parameters
            .Add(component => component.Product, product));

        Assert.That(card.Find("h2").TextContent, Is.EqualTo("Laptop"));
        Assert.That(card.Markup, Does.Contain("$999.99"));
        Assert.That(card.Markup, Does.Contain("Electronics"));
        Assert.That(card.Find("img").GetAttribute("src"), Is.EqualTo("images/products/1.jpg"));
        Assert.That(card.Find("img").GetAttribute("alt"), Is.EqualTo("Laptop"));
        Assert.That(card.Find("button").TextContent.Trim(), Is.EqualTo("Add to Cart"));
    }

    [Test]
    public void ProductCard_RaisesAddToCartEventWithProduct()
    {
        var product = new Product
        {
            ProductID = 1,
            Name = "Laptop",
            Price = 999.99m,
            Category = "Electronics"
        };
        Product? received = null;

        IRenderedComponent<ProductCard> card = Render<ProductCard>(parameters => parameters
            .Add(component => component.Product, product)
            .Add(component => component.OnAddToCart, EventCallback.Factory.Create<Product>(this, value => received = value)));

        card.Find("button").Click();

        Assert.That(received, Is.Not.Null);
        Assert.That(received!.ProductID, Is.EqualTo(1));
        Assert.That(received.Name, Is.EqualTo("Laptop"));
    }
}
