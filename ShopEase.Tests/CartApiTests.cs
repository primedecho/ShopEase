using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using ShopEase.Shared.Contracts;

namespace ShopEase.Tests;

public class CartApiTests
{
    private WebApplicationFactory<Program> _factory = null!;
    private HttpClient _client = null!;

    [OneTimeSetUp]
    public async Task OneTimeSetUp()
    {
        await TestDatabase.EnsureReadyAsync();
        Environment.SetEnvironmentVariable("ConnectionStrings__ShopEase", TestDatabase.GetConnectionString());

        _factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Development");
        });
        _client = _factory.CreateClient();
    }

    [OneTimeTearDown]
    public void OneTimeTearDown()
    {
        _client.Dispose();
        _factory.Dispose();
    }

    [Test]
    public async Task GetProducts_ReturnsSeededCatalogue()
    {
        HttpResponseMessage response = await _client.GetAsync("/api/products");
        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));

        List<ProductDto>? products = await response.Content.ReadFromJsonAsync<List<ProductDto>>();
        Assert.That(products, Is.Not.Null);
        Assert.That(products!, Has.Count.GreaterThanOrEqualTo(12));
        Assert.That(products!.Select(product => product.Category).Distinct().Count(), Is.GreaterThanOrEqualTo(3));
    }

    [Test]
    public async Task GetProductById_ReturnsNotFoundForUnknownId()
    {
        HttpResponseMessage response = await _client.GetAsync("/api/products/9999");
        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
    }

    [Test]
    public async Task CartEndpoints_AddRemoveAndTotalUseAuthenticatedUserCart()
    {
        using HttpClient client = _factory.CreateClient();
        await AuthTestClient.RegisterAsync(client);

        HttpResponseMessage firstResponse = await AuthTestClient.PostJsonAsync(
            client,
            "/api/cart/items",
            new AddCartItemRequest { ProductID = 1 });
        HttpResponseMessage secondResponse = await AuthTestClient.PostJsonAsync(
            client,
            "/api/cart/items",
            new AddCartItemRequest { ProductID = 2 });
        Assert.That(firstResponse.StatusCode, Is.EqualTo(HttpStatusCode.Created));
        Assert.That(secondResponse.StatusCode, Is.EqualTo(HttpStatusCode.Created));

        HttpResponseMessage cartResponse = await client.GetAsync("/api/cart");
        CartDto? cart = await cartResponse.Content.ReadFromJsonAsync<CartDto>();
        Assert.That(cartResponse.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        Assert.That(cart, Is.Not.Null);
        Assert.That(cart!.Items, Has.Count.EqualTo(2));
        Assert.That(cart.Total, Is.EqualTo(1024.49m));

        HttpResponseMessage removeResponse = await AuthTestClient.DeleteAsync(client, "/api/cart/items/1");
        Assert.That(removeResponse.StatusCode, Is.EqualTo(HttpStatusCode.OK));

        HttpResponseMessage totalResponse = await client.GetAsync("/api/cart/total");
        CartTotalDto? total = await totalResponse.Content.ReadFromJsonAsync<CartTotalDto>();
        Assert.That(totalResponse.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        Assert.That(total, Is.Not.Null);
        Assert.That(total!.Total, Is.EqualTo(24.50m));
    }

    [Test]
    public async Task AddItem_RejectsInvalidProductId()
    {
        using HttpClient client = _factory.CreateClient();
        await AuthTestClient.RegisterAsync(client);

        HttpResponseMessage response = await AuthTestClient.PostJsonAsync(
            client,
            "/api/cart/items",
            new AddCartItemRequest { ProductID = 0 });

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
    }
}
