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
        string connectionString = TestDatabase.GetConnectionString();
        Environment.SetEnvironmentVariable("ConnectionStrings__ShopEase", connectionString);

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
    public async Task CartEndpoints_AddRemoveAndTotalUseIsolatedDevelopmentCart()
    {
        string cartKey = $"api{Guid.NewGuid():N}"[..16];
        using HttpRequestMessage firstAdd = CreateCartRequest(HttpMethod.Post, "/api/cart/items", cartKey, new AddCartItemRequest { ProductID = 1 });
        using HttpRequestMessage secondAdd = CreateCartRequest(HttpMethod.Post, "/api/cart/items", cartKey, new AddCartItemRequest { ProductID = 2 });

        HttpResponseMessage firstResponse = await _client.SendAsync(firstAdd);
        HttpResponseMessage secondResponse = await _client.SendAsync(secondAdd);
        Assert.That(firstResponse.StatusCode, Is.EqualTo(HttpStatusCode.Created));
        Assert.That(secondResponse.StatusCode, Is.EqualTo(HttpStatusCode.Created));

        using HttpRequestMessage getCart = CreateCartRequest(HttpMethod.Get, "/api/cart", cartKey);
        HttpResponseMessage cartResponse = await _client.SendAsync(getCart);
        CartDto? cart = await cartResponse.Content.ReadFromJsonAsync<CartDto>();
        Assert.That(cartResponse.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        Assert.That(cart, Is.Not.Null);
        Assert.That(cart!.Items, Has.Count.EqualTo(2));
        Assert.That(cart.Total, Is.EqualTo(1024.49m));

        using HttpRequestMessage remove = CreateCartRequest(HttpMethod.Delete, "/api/cart/items/1", cartKey);
        HttpResponseMessage removeResponse = await _client.SendAsync(remove);
        Assert.That(removeResponse.StatusCode, Is.EqualTo(HttpStatusCode.OK));

        using HttpRequestMessage totalRequest = CreateCartRequest(HttpMethod.Get, "/api/cart/total", cartKey);
        HttpResponseMessage totalResponse = await _client.SendAsync(totalRequest);
        CartTotalDto? total = await totalResponse.Content.ReadFromJsonAsync<CartTotalDto>();
        Assert.That(totalResponse.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        Assert.That(total, Is.Not.Null);
        Assert.That(total!.Total, Is.EqualTo(24.50m));
    }

    [Test]
    public async Task AddItem_RejectsInvalidProductId()
    {
        string cartKey = $"api{Guid.NewGuid():N}"[..16];
        using HttpRequestMessage request = CreateCartRequest(
            HttpMethod.Post,
            "/api/cart/items",
            cartKey,
            new AddCartItemRequest { ProductID = 0 });

        HttpResponseMessage response = await _client.SendAsync(request);
        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
    }

    private static HttpRequestMessage CreateCartRequest(HttpMethod method, string url, string cartKey, object? body = null)
    {
        HttpRequestMessage request = new(method, url);
        request.Headers.Add("X-ShopEase-Cart-Key", cartKey);
        if (body is not null)
        {
            request.Content = JsonContent.Create(body);
        }

        return request;
    }
}
