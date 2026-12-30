using Microsoft.EntityFrameworkCore;
using ShopEase.Api.Data;
using ShopEase.Api.Repositories;
using ShopEase.Core.Models;
using ShopEase.Core.Services;

namespace ShopEase.Tests;

public class CartPersistenceTests
{
    [OneTimeSetUp]
    public async Task OneTimeSetUp()
    {
        await TestDatabase.EnsureReadyAsync();
    }

    [Test]
    public async Task AddAndRemove_PersistCartItemsInProductsTable()
    {
        string cartKey = $"test{Guid.NewGuid():N}"[..16];

        await using ShopEaseDbContext context = TestDatabase.CreateContext();
        CartService cartService = new(new CatalogRepository(context), new CartRepository(context));

        CartOperationResult firstAdd = await cartService.AddProductAsync(cartKey, 1);
        CartOperationResult secondAdd = await cartService.AddProductAsync(cartKey, 2);

        Assert.That(firstAdd.Succeeded, Is.True);
        Assert.That(secondAdd.Succeeded, Is.True);

        int persistedAfterAdd = await context.CartItems.CountAsync(item => item.CartKey == cartKey);
        Assert.That(persistedAfterAdd, Is.EqualTo(2));

        IReadOnlyList<CartLine> items = await cartService.GetCartItemsAsync(cartKey);
        Assert.That(items, Has.Count.EqualTo(2));
        Assert.That(await cartService.CalculateTotalAsync(cartKey), Is.EqualTo(1024.49m));

        CartOperationResult remove = await cartService.RemoveProductAsync(cartKey, 1);
        Assert.That(remove.Succeeded, Is.True);

        int persistedAfterRemove = await context.CartItems.CountAsync(item => item.CartKey == cartKey);
        Assert.That(persistedAfterRemove, Is.EqualTo(1));

        IReadOnlyList<CartLine> remaining = await cartService.GetCartItemsAsync(cartKey);
        Assert.That(remaining, Has.Count.EqualTo(1));
        Assert.That(remaining[0].Product.ProductID, Is.EqualTo(2));
        Assert.That(await cartService.CalculateTotalAsync(cartKey), Is.EqualTo(24.50m));

        context.CartItems.RemoveRange(context.CartItems.Where(item => item.CartKey == cartKey));
        await context.SaveChangesAsync();
    }

    [Test]
    public async Task DuplicateAdds_IncrementQuantityAndUseCataloguePrice()
    {
        string cartKey = $"test{Guid.NewGuid():N}"[..16];

        await using ShopEaseDbContext context = TestDatabase.CreateContext();
        CartService cartService = new(new CatalogRepository(context), new CartRepository(context));

        await cartService.AddProductAsync(cartKey, 1);
        await cartService.AddProductAsync(cartKey, 1);

        var persisted = await context.CartItems.SingleAsync(item => item.CartKey == cartKey && item.ProductID == 1);
        Assert.That(persisted.Quantity, Is.EqualTo(2));
        Assert.That(persisted.UnitPrice, Is.EqualTo(999.99m));
        Assert.That(await cartService.CalculateTotalAsync(cartKey), Is.EqualTo(1999.98m));

        context.CartItems.RemoveRange(context.CartItems.Where(item => item.CartKey == cartKey));
        await context.SaveChangesAsync();
    }

    [Test]
    public async Task AddProduct_RejectsUnknownCatalogueId()
    {
        string cartKey = $"test{Guid.NewGuid():N}"[..16];

        await using ShopEaseDbContext context = TestDatabase.CreateContext();
        CartService cartService = new(new CatalogRepository(context), new CartRepository(context));

        CartOperationResult result = await cartService.AddProductAsync(cartKey, 9999);

        Assert.That(result.Succeeded, Is.False);
        Assert.That(await context.CartItems.CountAsync(item => item.CartKey == cartKey), Is.EqualTo(0));
    }
}
