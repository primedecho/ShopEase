using System.Net;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace ShopEase.Tests;

public class CartProductionAccessTests
{
    [Test]
    public async Task CartEndpoints_RequireAuthenticationOutsideDevelopment()
    {
        await TestDatabase.EnsureReadyAsync();
        Environment.SetEnvironmentVariable("ConnectionStrings__ShopEase", TestDatabase.GetConnectionString());

        await using WebApplicationFactory<Program> factory = new WebApplicationFactory<Program>()
            .WithWebHostBuilder(builder => builder.UseEnvironment("Production"));
        using HttpClient client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });

        HttpResponseMessage cart = await client.GetAsync("/api/cart");
        HttpResponseMessage total = await client.GetAsync("/api/cart/total");
        HttpResponseMessage swagger = await client.GetAsync("/swagger");

        Assert.That(cart.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
        Assert.That(total.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
        Assert.That(swagger.StatusCode, Is.Not.EqualTo(HttpStatusCode.OK));
    }
}
