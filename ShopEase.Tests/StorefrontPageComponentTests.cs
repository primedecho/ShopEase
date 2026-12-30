using System.Net;
using Bunit;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.JSInterop;
using ShopEase.Client.Pages;
using ShopEase.Client.Services;

namespace ShopEase.Tests;

public class StorefrontPageComponentTests : BunitContext
{
    private readonly SwitchableHandler _handler = new();

    public StorefrontPageComponentTests()
    {
        var httpClient = new HttpClient(_handler) { BaseAddress = new Uri("https://localhost:7201/") };
        Services.AddSingleton(httpClient);
        Services.AddSingleton<IJSRuntime>(new FakeJsRuntime());
        Services.AddSingleton<CartKeyService>();
        Services.AddSingleton<ProductApiService>();
        Services.AddSingleton<CartApiService>();
        Services.AddSingleton<CartStateService>();
    }

    [Test]
    public void ProductsPage_RendersMultipleProductCards()
    {
        UseCatalogue(
            """
            [
              {"productID":1,"name":"Laptop","price":999.99,"category":"Electronics"},
              {"productID":2,"name":"Wireless Mouse","price":24.50,"category":"Electronics"}
            ]
            """);

        IRenderedComponent<Products> page = Render<Products>();

        page.WaitForAssertion(() => Assert.That(page.FindAll(".product-card"), Has.Count.EqualTo(2)));
        Assert.That(page.Markup, Does.Contain("Laptop"));
        Assert.That(page.Markup, Does.Contain("Wireless Mouse"));
        Assert.That(page.FindAll("button").Count(button => button.TextContent.Contains("Add to Cart")), Is.EqualTo(2));
    }

    [Test]
    public void ProductsPage_ShowsEmptyCatalogueMessage()
    {
        UseCatalogue("[]");

        IRenderedComponent<Products> page = Render<Products>();

        page.WaitForAssertion(() => Assert.That(page.Markup, Does.Contain("No products are available in the catalogue.")));
        Assert.That(page.FindAll(".product-card"), Is.Empty);
    }

    [Test]
    public void ProductsPage_ShowsApiErrorMessage()
    {
        _handler.Responder = request =>
        {
            if (request.RequestUri!.AbsolutePath == "/api/products")
            {
                return Task.FromResult(new HttpResponseMessage(HttpStatusCode.InternalServerError));
            }

            return Task.FromResult(StubHttpMessageHandler.Json(HttpStatusCode.OK, """{"items":[],"total":0}"""));
        };

        IRenderedComponent<Products> page = Render<Products>();

        page.WaitForAssertion(() =>
            Assert.That(page.Markup, Does.Contain("Products could not be loaded from the API.")));
    }

    [Test]
    public async Task ProductsPage_ShowsLoadingStateBeforeCatalogueArrives()
    {
        var release = new TaskCompletionSource();
        _handler.Responder = async request =>
        {
            if (request.RequestUri!.AbsolutePath == "/api/products")
            {
                await release.Task;
                return StubHttpMessageHandler.Json(
                    HttpStatusCode.OK,
                    """[{"productID":1,"name":"Laptop","price":999.99,"category":"Electronics"}]""");
            }

            return StubHttpMessageHandler.Json(HttpStatusCode.OK, """{"items":[],"total":0}""");
        };

        IRenderedComponent<Products> page = Render<Products>();
        page.WaitForAssertion(() => Assert.That(page.Markup, Does.Contain("Loading products...")));

        release.TrySetResult();
        page.WaitForState(() => page.Markup.Contains("Laptop", StringComparison.Ordinal));
        Assert.That(page.Markup, Does.Contain("Laptop"));
    }

    [Test]
    public void ProductsPage_FiltersBySearchAndShowsEmptyResults()
    {
        UseCatalogue(
            """
            [
              {"productID":1,"name":"Laptop","price":999.99,"category":"Electronics"},
              {"productID":5,"name":"The Pragmatic Programmer","price":42.00,"category":"Books"}
            ]
            """);

        IRenderedComponent<Products> page = Render<Products>();
        page.WaitForAssertion(() => Assert.That(page.FindAll(".product-card"), Has.Count.EqualTo(2)));

        page.Find("#product-search").Input("laptop");
        page.WaitForAssertion(() => Assert.That(page.FindAll(".product-card"), Has.Count.EqualTo(1)));
        Assert.That(page.Markup, Does.Contain("Laptop"));
        Assert.That(page.Markup, Does.Not.Contain("The Pragmatic Programmer"));

        page.Find("#product-search").Input("zzzz");
        page.WaitForAssertion(() => Assert.That(page.Markup, Does.Contain("No products match your search.")));
        Assert.That(page.FindAll(".product-card"), Is.Empty);
    }

    [Test]
    public void CartPage_ShowsEmptyCartMessage()
    {
        _handler.Responder = _ => Task.FromResult(
            StubHttpMessageHandler.Json(HttpStatusCode.OK, """{"items":[],"total":0}"""));

        IRenderedComponent<Cart> page = Render<Cart>();

        page.WaitForAssertion(() =>
            Assert.That(page.Markup, Does.Contain("Your cart is empty. Add products from the catalogue to get started.")));
    }

    [Test]
    public void CartPage_ShowsItemsQuantitiesAndTotalThenRemovesProduct()
    {
        int remainingQuantity = 2;
        _handler.Responder = request =>
        {
            if (request.Method == HttpMethod.Delete)
            {
                remainingQuantity = 1;
            }

            decimal total = 24.50m * remainingQuantity;
            string totalText = total.ToString(System.Globalization.CultureInfo.InvariantCulture);
            return Task.FromResult(StubHttpMessageHandler.Json(
                HttpStatusCode.OK,
                $$"""{"items":[{"productID":2,"name":"Wireless Mouse","price":24.50,"category":"Electronics","quantity":{{remainingQuantity}},"lineTotal":{{totalText}}}],"total":{{totalText}}}"""));
        };

        IRenderedComponent<Cart> page = Render<Cart>();
        page.WaitForAssertion(() => Assert.That(page.Markup, Does.Contain("Quantity: 2")));
        Assert.That(page.Markup, Does.Contain("Total price"));
        Assert.That(page.Markup, Does.Contain("$49.00"));

        page.Find("button").Click();

        page.WaitForAssertion(() => Assert.That(page.Markup, Does.Contain("Quantity: 1")));
        Assert.That(page.Markup, Does.Contain("$24.50"));
    }

    [Test]
    public void CartPage_ShowsApiErrorMessage()
    {
        _handler.Responder = _ => Task.FromResult(new HttpResponseMessage(HttpStatusCode.InternalServerError));

        IRenderedComponent<Cart> page = Render<Cart>();

        page.WaitForAssertion(() =>
            Assert.That(page.Markup, Does.Contain("The cart could not be loaded from the API.")));
    }

    private void UseCatalogue(string productsJson)
    {
        _handler.Responder = request =>
        {
            if (request.RequestUri!.AbsolutePath == "/api/products")
            {
                return Task.FromResult(StubHttpMessageHandler.Json(HttpStatusCode.OK, productsJson));
            }

            return Task.FromResult(StubHttpMessageHandler.Json(HttpStatusCode.OK, """{"items":[],"total":0}"""));
        };
    }

    private sealed class FakeJsRuntime : IJSRuntime
    {
        public ValueTask<TValue> InvokeAsync<TValue>(string identifier, object?[]? args)
        {
            try
            {
                if (identifier == "shopEaseStorage.get")
                {
                    return ValueTask.FromResult((TValue)(object)"testdevcart01");
                }

                return ValueTask.FromResult(default(TValue)!);
            }
            catch (InvalidOperationException)
            {
                return ValueTask.FromResult(default(TValue)!);
            }
        }

        public ValueTask<TValue> InvokeAsync<TValue>(string identifier, CancellationToken cancellationToken, object?[]? args)
        {
            try
            {
                return InvokeAsync<TValue>(identifier, args);
            }
            catch (InvalidOperationException)
            {
                return ValueTask.FromResult(default(TValue)!);
            }
        }
    }

    private sealed class SwitchableHandler : HttpMessageHandler
    {
        public Func<HttpRequestMessage, Task<HttpResponseMessage>> Responder { get; set; } =
            _ => Task.FromResult(new HttpResponseMessage(HttpStatusCode.NotFound));

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            return Responder(request);
        }
    }
}
