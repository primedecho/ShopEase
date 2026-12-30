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
        await using ShopEaseDbContext context = TestDatabase.CreateContext();
        string userId = await TestIdentityUsers.CreateAsync(context);
        CartService cartService = new(new CatalogRepository(context), new CartRepository(context));

        try
        {
            CartOperationResult firstAdd = await cartService.AddProductAsync(userId, 1);
            CartOperationResult secondAdd = await cartService.AddProductAsync(userId, 2);

            Assert.That(firstAdd.Succeeded, Is.True);
            Assert.That(secondAdd.Succeeded, Is.True);

            int persistedAfterAdd = await context.CartItems.CountAsync(item => item.UserId == userId);
            Assert.That(persistedAfterAdd, Is.EqualTo(2));

            IReadOnlyList<CartLine> items = await cartService.GetCartItemsAsync(userId);
            Assert.That(items, Has.Count.EqualTo(2));
            Assert.That(await cartService.CalculateTotalAsync(userId), Is.EqualTo(1024.49m));

            CartOperationResult remove = await cartService.RemoveProductAsync(userId, 1);
            Assert.That(remove.Succeeded, Is.True);

            int persistedAfterRemove = await context.CartItems.CountAsync(item => item.UserId == userId);
            Assert.That(persistedAfterRemove, Is.EqualTo(1));

            IReadOnlyList<CartLine> remaining = await cartService.GetCartItemsAsync(userId);
            Assert.That(remaining, Has.Count.EqualTo(1));
            Assert.That(remaining[0].Product.ProductID, Is.EqualTo(2));
            Assert.That(await cartService.CalculateTotalAsync(userId), Is.EqualTo(24.50m));
        }
        finally
        {
            await TestIdentityUsers.DeleteAsync(context, userId);
        }
    }

    [Test]
    public async Task DuplicateAdds_IncrementQuantityAndUseCataloguePrice()
    {
        await using ShopEaseDbContext context = TestDatabase.CreateContext();
        string userId = await TestIdentityUsers.CreateAsync(context);
        CartService cartService = new(new CatalogRepository(context), new CartRepository(context));

        try
        {
            await cartService.AddProductAsync(userId, 1);
            await cartService.AddProductAsync(userId, 1);

            var persisted = await context.CartItems.SingleAsync(item => item.UserId == userId && item.ProductID == 1);
            Assert.That(persisted.Quantity, Is.EqualTo(2));
            Assert.That(persisted.UnitPrice, Is.EqualTo(999.99m));
            Assert.That(await cartService.CalculateTotalAsync(userId), Is.EqualTo(1999.98m));
        }
        finally
        {
            await TestIdentityUsers.DeleteAsync(context, userId);
        }
    }

    [Test]
    public async Task AddProduct_RejectsUnknownCatalogueId()
    {
        await using ShopEaseDbContext context = TestDatabase.CreateContext();
        string userId = await TestIdentityUsers.CreateAsync(context);
        CartService cartService = new(new CatalogRepository(context), new CartRepository(context));

        try
        {
            CartOperationResult result = await cartService.AddProductAsync(userId, 9999);

            Assert.That(result.Succeeded, Is.False);
            Assert.That(await context.CartItems.CountAsync(item => item.UserId == userId), Is.EqualTo(0));
        }
        finally
        {
            await TestIdentityUsers.DeleteAsync(context, userId);
        }
    }

    [Test]
    public async Task CartItems_AreIsolatedByAuthenticatedUserId()
    {
        await using ShopEaseDbContext context = TestDatabase.CreateContext();
        string firstUserId = await TestIdentityUsers.CreateAsync(context);
        string secondUserId = await TestIdentityUsers.CreateAsync(context);
        CartService cartService = new(new CatalogRepository(context), new CartRepository(context));

        try
        {
            await cartService.AddProductAsync(firstUserId, 1);
            IReadOnlyList<CartLine> secondCart = await cartService.GetCartItemsAsync(secondUserId);

            Assert.That(secondCart, Is.Empty);
            Assert.That(await context.CartItems.CountAsync(item => item.UserId == firstUserId), Is.EqualTo(1));
        }
        finally
        {
            await TestIdentityUsers.DeleteAsync(context, firstUserId);
            await TestIdentityUsers.DeleteAsync(context, secondUserId);
        }
    }
}
