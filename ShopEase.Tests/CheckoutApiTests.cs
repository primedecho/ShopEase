using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using ShopEase.Api.Data;
using ShopEase.Shared.Contracts;

namespace ShopEase.Tests;

public class CheckoutApiTests
{
    private WebApplicationFactory<Program> _factory = null!;

    [OneTimeSetUp]
    public async Task OneTimeSetUp()
    {
        await TestDatabase.EnsureReadyAsync();
        Environment.SetEnvironmentVariable("ConnectionStrings__ShopEase", TestDatabase.GetConnectionString());
        _factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Development");
        });
    }

    [OneTimeTearDown]
    public void OneTimeTearDown()
    {
        _factory.Dispose();
    }

    [Test]
    public async Task Checkout_CreatesDemonstrationOrderAndClearsCart()
    {
        using HttpClient client = _factory.CreateClient();
        string email = AuthTestClient.NewEmail("checkout");
        await AuthTestClient.RegisterAsync(client, email);

        HttpResponseMessage firstAdd = await AuthTestClient.PostJsonAsync(
            client,
            "/api/cart/items",
            new AddCartItemRequest { ProductID = 1 });
        HttpResponseMessage secondAdd = await AuthTestClient.PostJsonAsync(
            client,
            "/api/cart/items",
            new AddCartItemRequest { ProductID = 2 });
        Assert.That(firstAdd.StatusCode, Is.EqualTo(HttpStatusCode.Created));
        Assert.That(secondAdd.StatusCode, Is.EqualTo(HttpStatusCode.Created));

        HttpResponseMessage checkout = await AuthTestClient.PostJsonAsync(client, "/api/checkout", new { });
        OrderDto? order = await checkout.Content.ReadFromJsonAsync<OrderDto>();
        Assert.That(checkout.StatusCode, Is.EqualTo(HttpStatusCode.Created));
        Assert.That(order, Is.Not.Null);
        Assert.That(order!.IsDemonstration, Is.True);
        Assert.That(order.Items, Has.Count.EqualTo(2));
        Assert.That(order.Total, Is.EqualTo(1024.49m));

        HttpResponseMessage cartResponse = await client.GetAsync("/api/cart");
        CartDto? cart = await cartResponse.Content.ReadFromJsonAsync<CartDto>();
        Assert.That(cart, Is.Not.Null);
        Assert.That(cart!.Items, Is.Empty);
        Assert.That(cart.Total, Is.EqualTo(0m));

        HttpResponseMessage confirmation = await client.GetAsync($"/api/orders/{order.OrderId}");
        OrderDto? stored = await confirmation.Content.ReadFromJsonAsync<OrderDto>();
        Assert.That(confirmation.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        Assert.That(stored, Is.Not.Null);
        Assert.That(stored!.Total, Is.EqualTo(1024.49m));

        await using ShopEaseDbContext context = TestDatabase.CreateContext();
        Assert.That(await context.Orders.CountAsync(item => item.OrderId == order.OrderId && item.IsDemonstration), Is.EqualTo(1));
        Assert.That(await context.OrderItems.CountAsync(item => item.OrderId == order.OrderId), Is.EqualTo(2));
    }

    [Test]
    public async Task Checkout_RejectsAnonymousAndEmptyCartRequests()
    {
        using HttpClient anonymous = _factory.CreateClient();
        HttpResponseMessage anonymousCheckout = await AuthTestClient.PostJsonAsync(anonymous, "/api/checkout", new { });
        Assert.That(anonymousCheckout.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));

        using HttpClient client = _factory.CreateClient();
        await AuthTestClient.RegisterAsync(client);
        HttpResponseMessage emptyCheckout = await AuthTestClient.PostJsonAsync(client, "/api/checkout", new { });
        Assert.That(emptyCheckout.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
    }

    [Test]
    public async Task GetOrder_RejectsAnotherUsersOrder()
    {
        using HttpClient owner = _factory.CreateClient();
        using HttpClient other = _factory.CreateClient();
        await AuthTestClient.RegisterAsync(owner, AuthTestClient.NewEmail("order-owner"));
        await AuthTestClient.RegisterAsync(other, AuthTestClient.NewEmail("order-other"));

        await AuthTestClient.PostJsonAsync(owner, "/api/cart/items", new AddCartItemRequest { ProductID = 1 });
        HttpResponseMessage checkout = await AuthTestClient.PostJsonAsync(owner, "/api/checkout", new { });
        OrderDto? order = await checkout.Content.ReadFromJsonAsync<OrderDto>();
        Assert.That(order, Is.Not.Null);

        HttpResponseMessage otherRead = await other.GetAsync($"/api/orders/{order!.OrderId}");
        HttpResponseMessage ownerCart = await other.GetAsync("/api/cart");
        CartDto? otherCart = await ownerCart.Content.ReadFromJsonAsync<CartDto>();

        Assert.That(otherRead.StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
        Assert.That(otherCart, Is.Not.Null);
        Assert.That(otherCart!.Items, Is.Empty);
    }
}
