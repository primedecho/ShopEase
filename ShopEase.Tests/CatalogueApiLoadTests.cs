using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using ShopEase.Shared.Contracts;

namespace ShopEase.Tests;

public class CatalogueApiLoadTests
{
    [Test]
    public async Task ProductsEndpoint_ReturnsMysqlCatalogueThroughApi()
    {
        await TestDatabase.EnsureReadyAsync();
        Environment.SetEnvironmentVariable("ConnectionStrings__ShopEase", TestDatabase.GetConnectionString());

        await using WebApplicationFactory<Program> factory = new WebApplicationFactory<Program>()
            .WithWebHostBuilder(builder => builder.UseEnvironment("Development"));
        using HttpClient client = factory.CreateClient();

        HttpResponseMessage response = await client.GetAsync("/api/products");
        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));

        List<ProductDto>? products = await response.Content.ReadFromJsonAsync<List<ProductDto>>();
        Assert.That(products, Is.Not.Null);
        Assert.That(products!, Has.Count.GreaterThanOrEqualTo(12));
        Assert.That(products!.Any(product => product.Name == "Laptop" && product.Price == 999.99m), Is.True);
    }
}
