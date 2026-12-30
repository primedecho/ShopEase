using System.Net;
using ShopEase.Client.Models;
using ShopEase.Client.Services;

namespace ShopEase.Tests;

public class ProductApiServiceTests
{
    [Test]
    public async Task GetProductsAsync_MapsCataloguePayloadFromApi()
    {
        var handler = new StubHttpMessageHandler(_ => StubHttpMessageHandler.Json(
            HttpStatusCode.OK,
            """
            [
              {"productID":1,"name":"Laptop","price":999.99,"category":"Electronics"},
              {"productID":2,"name":"Wireless Mouse","price":24.50,"category":"Electronics"}
            ]
            """));

        var service = new ProductApiService(new HttpClient(handler) { BaseAddress = new Uri("https://localhost:7201/") });
        IReadOnlyList<Product> products = await service.GetProductsAsync();

        Assert.That(products, Has.Count.EqualTo(2));
        Assert.That(products[0].Name, Is.EqualTo("Laptop"));
        Assert.That(products[0].Price, Is.EqualTo(999.99m));
        Assert.That(products[0].ImageUrl, Is.EqualTo("images/electronics.svg"));
        Assert.That(handler.Requests[0].RequestUri!.AbsolutePath, Is.EqualTo("/api/products"));
    }

    [Test]
    public void GetProductsAsync_ThrowsWhenApiFails()
    {
        var handler = new StubHttpMessageHandler(_ => new HttpResponseMessage(HttpStatusCode.InternalServerError));
        var service = new ProductApiService(new HttpClient(handler) { BaseAddress = new Uri("https://localhost:7201/") });

        Assert.ThrowsAsync<HttpRequestException>(() => service.GetProductsAsync());
    }
}
