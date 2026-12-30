using System.Net;
using ShopEase.Client.Models;
using ShopEase.Client.Services;

namespace ShopEase.Tests;

public class CartStateServiceTests
{
    [Test]
    public async Task AddAndRemove_RefreshCartCountAndTotal()
    {
        int addCalls = 0;
        var handler = new StubHttpMessageHandler(request =>
        {
            string path = request.RequestUri!.AbsolutePath;
            if (request.Method == HttpMethod.Get && path == "/api/auth/me")
            {
                return StubHttpMessageHandler.Json(HttpStatusCode.OK, """{"email":"shopper@example.com"}""");
            }

            if (request.Method == HttpMethod.Get && path == "/api/auth/antiforgery")
            {
                return StubHttpMessageHandler.Json(HttpStatusCode.OK, """{"token":"test-antiforgery-token"}""");
            }

            if (request.Method == HttpMethod.Get && path == "/api/cart")
            {
                return StubHttpMessageHandler.Json(HttpStatusCode.OK, """{"items":[],"total":0}""");
            }

            if (request.Method == HttpMethod.Post && path == "/api/cart/items")
            {
                addCalls++;
                return StubHttpMessageHandler.Json(
                    HttpStatusCode.Created,
                    """{"items":[{"productID":1,"name":"Laptop","price":999.99,"category":"Electronics","quantity":1,"lineTotal":999.99}],"total":999.99}""");
            }

            if (request.Method == HttpMethod.Delete && path == "/api/cart/items/1")
            {
                return StubHttpMessageHandler.Json(HttpStatusCode.OK, """{"items":[],"total":0}""");
            }

            return new HttpResponseMessage(HttpStatusCode.NotFound);
        });

        CartStateService state = CreateState(handler);
        await state.RefreshAsync();
        Assert.That(state.ItemCount, Is.EqualTo(0));

        await state.AddProductAsync(new Product { ProductID = 1, Name = "Laptop", Price = 999.99m, Category = "Electronics" });
        Assert.That(state.ItemCount, Is.EqualTo(1));
        Assert.That(state.Total, Is.EqualTo(999.99m));

        await state.RemoveProductAsync(1);
        Assert.That(state.Items, Is.Empty);
        Assert.That(state.Total, Is.EqualTo(0m));
        Assert.That(addCalls, Is.EqualTo(1));
    }

    [Test]
    public async Task AddProductAsync_IgnoresDuplicateRequestsWhileBusy()
    {
        var started = new TaskCompletionSource();
        var release = new TaskCompletionSource();
        int addCalls = 0;

        var handler = new DelayedHandler(async request =>
        {
            if (request.Method == HttpMethod.Get && request.RequestUri!.AbsolutePath == "/api/auth/me")
            {
                return StubHttpMessageHandler.Json(HttpStatusCode.OK, """{"email":"shopper@example.com"}""");
            }

            if (request.Method == HttpMethod.Get && request.RequestUri!.AbsolutePath == "/api/auth/antiforgery")
            {
                return StubHttpMessageHandler.Json(HttpStatusCode.OK, """{"token":"test-antiforgery-token"}""");
            }

            if (request.Method == HttpMethod.Post)
            {
                addCalls++;
                started.TrySetResult();
                await release.Task;
                return StubHttpMessageHandler.Json(
                    HttpStatusCode.Created,
                    """{"items":[{"productID":1,"name":"Laptop","price":999.99,"category":"Electronics","quantity":1,"lineTotal":999.99}],"total":999.99}""");
            }

            return StubHttpMessageHandler.Json(HttpStatusCode.OK, """{"items":[],"total":0}""");
        });

        CartStateService state = CreateState(handler);
        Product laptop = new() { ProductID = 1, Name = "Laptop", Price = 999.99m, Category = "Electronics" };

        Task first = state.AddProductAsync(laptop);
        await started.Task;
        Task second = state.AddProductAsync(laptop);
        release.SetResult();
        await Task.WhenAll(first, second);

        Assert.That(addCalls, Is.EqualTo(1));
        Assert.That(state.ItemCount, Is.EqualTo(1));
    }

    [Test]
    public async Task RefreshAsync_WaitsForInFlightAddAndThenLoadsCart()
    {
        var started = new TaskCompletionSource();
        var release = new TaskCompletionSource();
        int getCalls = 0;

        var handler = new DelayedHandler(async request =>
        {
            if (request.Method == HttpMethod.Get && request.RequestUri!.AbsolutePath == "/api/auth/me")
            {
                return StubHttpMessageHandler.Json(HttpStatusCode.OK, """{"email":"shopper@example.com"}""");
            }

            if (request.Method == HttpMethod.Get && request.RequestUri!.AbsolutePath == "/api/auth/antiforgery")
            {
                return StubHttpMessageHandler.Json(HttpStatusCode.OK, """{"token":"test-antiforgery-token"}""");
            }

            if (request.Method == HttpMethod.Post)
            {
                started.TrySetResult();
                await release.Task;
                return StubHttpMessageHandler.Json(
                    HttpStatusCode.Created,
                    """{"items":[{"productID":1,"name":"Laptop","price":999.99,"category":"Electronics","quantity":1,"lineTotal":999.99}],"total":999.99}""");
            }

            getCalls++;
            return StubHttpMessageHandler.Json(
                HttpStatusCode.OK,
                """{"items":[{"productID":1,"name":"Laptop","price":999.99,"category":"Electronics","quantity":1,"lineTotal":999.99}],"total":999.99}""");
        });

        CartStateService state = CreateState(handler);
        Product laptop = new() { ProductID = 1, Name = "Laptop", Price = 999.99m, Category = "Electronics" };

        Task add = state.AddProductAsync(laptop);
        await started.Task;
        Task refresh = state.RefreshAsync();
        release.SetResult();
        await Task.WhenAll(add, refresh);

        Assert.That(getCalls, Is.EqualTo(1));
        Assert.That(state.ItemCount, Is.EqualTo(1));
        Assert.That(state.Total, Is.EqualTo(999.99m));
    }

    [Test]
    public async Task RefreshAsync_RestoresCachedCartThenUsesServerTotals()
    {
        var cache = new MemoryCartCache();
        await cache.WriteAsync("shopper@example.com", new ShopEase.Shared.Contracts.CartDto
        {
            Items =
            [
                new ShopEase.Shared.Contracts.CartItemDto
                {
                    ProductID = 1,
                    Name = "Laptop",
                    Price = 1.00m,
                    Category = "Electronics",
                    Quantity = 1,
                    LineTotal = 1.00m
                }
            ],
            Total = 1.00m
        });

        var handler = new StubHttpMessageHandler(request =>
        {
            string path = request.RequestUri!.AbsolutePath;
            if (request.Method == HttpMethod.Get && path == "/api/auth/me")
            {
                return StubHttpMessageHandler.Json(HttpStatusCode.OK, """{"email":"shopper@example.com"}""");
            }

            return StubHttpMessageHandler.Json(
                HttpStatusCode.OK,
                """{"items":[{"productID":1,"name":"Laptop","price":999.99,"category":"Electronics","quantity":1,"lineTotal":999.99}],"total":999.99}""");
        });

        var httpClient = new HttpClient(handler) { BaseAddress = new Uri("https://localhost:7201/") };
        var antiforgeryService = new AntiforgeryService(httpClient);
        CartStateService state = new(
            new CartApiService(httpClient, antiforgeryService),
            cache,
            new AuthApiService(httpClient, antiforgeryService));

        await state.RefreshAsync();

        Assert.That(state.Total, Is.EqualTo(999.99m));
        Assert.That(state.Items[0].Price, Is.EqualTo(999.99m));
    }

    [Test]
    public async Task ClearAsync_RemovesCachedCartForCurrentUser()
    {
        var cache = new MemoryCartCache();
        var handler = new StubHttpMessageHandler(request =>
        {
            if (request.RequestUri!.AbsolutePath == "/api/auth/me")
            {
                return StubHttpMessageHandler.Json(HttpStatusCode.OK, """{"email":"shopper@example.com"}""");
            }

            return StubHttpMessageHandler.Json(HttpStatusCode.OK, """{"items":[],"total":0}""");
        });
        var httpClient = new HttpClient(handler) { BaseAddress = new Uri("https://localhost:7201/") };
        var antiforgeryService = new AntiforgeryService(httpClient);
        CartStateService state = new(
            new CartApiService(httpClient, antiforgeryService),
            cache,
            new AuthApiService(httpClient, antiforgeryService));

        await state.RefreshAsync();
        await cache.WriteAsync("shopper@example.com", new ShopEase.Shared.Contracts.CartDto { Total = 10m });
        await state.ClearAsync();

        Assert.That(cache.Contains("shopper@example.com"), Is.False);
        Assert.That(state.ItemCount, Is.EqualTo(0));
    }

    private static CartStateService CreateState(HttpMessageHandler handler)
    {
        var httpClient = new HttpClient(handler) { BaseAddress = new Uri("https://localhost:7201/") };
        var antiforgeryService = new AntiforgeryService(httpClient);
        return new CartStateService(
            new CartApiService(httpClient, antiforgeryService),
            new MemoryCartCache(),
            new AuthApiService(httpClient, antiforgeryService));
    }

    private sealed class DelayedHandler : HttpMessageHandler
    {
        private readonly Func<HttpRequestMessage, Task<HttpResponseMessage>> _responder;

        public DelayedHandler(Func<HttpRequestMessage, Task<HttpResponseMessage>> responder)
        {
            _responder = responder;
        }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            return _responder(request);
        }
    }
}
